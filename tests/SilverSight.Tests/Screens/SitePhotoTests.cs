using System.Buffers.Binary;
using SilverSight.Game.Art;
using SilverSight.Game.Screens;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Screens;

/// <summary>
/// The site photograph in every dossier (R35; Gavin, 25 Dec 2026: "the missions need pictures added in
/// the dossiers"): each case on the desk has a picture of its own place, and the picture is one the game
/// can load.
/// </summary>
public sealed class SitePhotoTests
{
    /// <summary>Every case that is played: the sixteen and the rig. The story's folder is read, not played, and has no site.</summary>
    public static TheoryData<string> DeskCases => [.. Cases.All(null).Where(entry => !entry.IsToRead).Select(entry => entry.Id)];

    /// <summary>Act Two's, and its bonus. They were looked for one at a time, mission by mission, and MANSION had none (Gavin, 1 Jan 2027).</summary>
    public static TheoryData<string> ActTwoCases => [.. Cases.ActTwo.Append(Cases.Rescue).Select(entry => entry.Id)];

    /// <summary>Act Three's, as each is built. FACTORY had none until COMMAND was given one.</summary>
    public static TheoryData<string> ActThreeCases => [.. Cases.ActThree.Where(entry => entry.Level is not null).Select(entry => entry.Id)];

    private static string PhotoOf(CaseEntry entry)
    {
        // As the dossier looks it up: a stand-in by its id, a campaign case by its level's one-word name.
        string? level = entry.Source == CaseSource.StandIn ? entry.Id : entry.Level;
        Assert.NotNull(level);
        return Path.Combine(RepoPaths.Root, "assets", TextureFiles.PhotosFolder, level + ".png");
    }

    [Fact]
    public void TheDeskIsTheSixteenAndTheRig()
    {
        Assert.Equal(17, DeskCases.Count);
    }

    [Theory]
    [MemberData(nameof(DeskCases))]
    [MemberData(nameof(ActTwoCases))]
    [MemberData(nameof(ActThreeCases))]
    public void EveryCaseOnTheDesk_HasASitePhotograph_ThatIsAPictureOfTheGamesOwnSize(string id)
    {
        CaseEntry entry = Cases.All(null).Concat(Cases.ActTwo).Append(Cases.Rescue).Concat(Cases.ActThree).First(found => found.Id == id);
        string file = PhotoOf(entry);
        Assert.True(File.Exists(file), $"{entry.Title} has no site photograph: {file}");

        // A PNG, whole, of the low-res picture's shape: the header says so, and the file ends as one does.
        byte[] bytes = File.ReadAllBytes(file);
        Assert.True(bytes.Length > 4000, $"{entry.Title}'s photograph is {bytes.Length} bytes: an empty picture");
        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], bytes[..8]);
        Assert.Equal("IHDR", System.Text.Encoding.ASCII.GetString(bytes, 12, 4));
        int width = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)), height = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
        Assert.InRange(width, 320, 426);
        Assert.Equal(240, height);
        Assert.Equal("IEND", System.Text.Encoding.ASCII.GetString(bytes, bytes.Length - 8, 4));
    }

    [Fact]
    public void NoTwoCasesShareAPhotograph()
    {
        string[] files = [.. Cases.All(null).Where(entry => !entry.IsToRead).Concat(Cases.ActTwo).Append(Cases.Rescue).Concat(Cases.ActThree.Where(entry => entry.Level is not null)).DistinctBy(entry => entry.Id).Select(PhotoOf)];
        Assert.Equal(files.Length, files.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(files.Length, files.Select(file => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)))).Distinct().Count());
    }
}
