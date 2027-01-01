using System.Text.Json;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

/// <summary>What a save file keeps about one case.</summary>
public sealed record CaseRecord
{
    /// <summary>The hardest clearance it has been closed at; <see cref="CaseLadder.Never"/> if it never has.</summary>
    public int BestClearance { get; init; } = CaseLadder.Never;

    /// <summary>The best time at each clearance, in seconds; 0 for none. Only a finish at that very clearance sets it.</summary>
    public float[] BestSeconds { get; init; } = new float[CaseLadder.Clearances];

    /// <summary>
    /// The badges earned on this case so far, by name (<see cref="BadgeKind"/>), at any clearance and over
    /// any number of runs. A file written before there were badges has none.
    /// </summary>
    public string[] Badges { get; init; } = [];

    /// <summary>
    /// The things brought back from this case, by the level's own name for each: every quest item held
    /// when it was closed, on any run (R22). The story dossier reads its hidden evidence from here. A file
    /// written before this was kept has none.
    /// </summary>
    public string[] Found { get; init; } = [];
}

/// <summary>
/// One save file (R14): a personnel card. Which cases are closed and at what clearance, the best times, the
/// time spent in the field, and the clearance last used. Never changed in place.
/// </summary>
public sealed record PersonnelFile
{
    /// <summary>The file layout's number, raised only if an old file could no longer be read.</summary>
    public int SchemaVersion { get; init; } = 1;

    /// <summary>The clearance last chosen: the one the clearance screen opens on.</summary>
    public int LastClearance { get; init; } = 1;

    /// <summary>Seconds spent in missions, finished or not.</summary>
    public float FieldSeconds { get; init; }

    /// <summary>Each case that has been closed, by its id.</summary>
    public Dictionary<string, CaseRecord> Cases { get; init; } = [];

    /// <summary>
    /// The ids of the cases whose long scene has been sat through, closed or not: it can be skipped from then on. A file written before
    /// this was kept has none.
    /// </summary>
    public string[] ScenesSeen { get; init; } = [];

    /// <summary>The achievements earned, by id, in the order they were (R68). A file written before there were any has none.</summary>
    public string[]? Feats { get; init; } = [];

    // Asked over and over while a mission runs, so nothing is made by asking.
    /// <summary>Whether an achievement has been earned.</summary>
    public bool HasFeat(string id) => Feats is not null && Array.IndexOf(Feats, id) >= 0;

    /// <summary>This file with some achievements earned. Only ever added to.</summary>
    public PersonnelFile WithFeats(IReadOnlyList<string> earned)
    {
        List<string> fresh = [.. earned.Where(id => !HasFeat(id)).Distinct()];
        return fresh.Count == 0 ? this : this with { Feats = [.. Feats ?? [], .. fresh] };
    }

    /// <summary>Whether a case's long scene has been sat through.</summary>
    public bool HasSeenScene(string caseId) => ScenesSeen is not null && Array.IndexOf(ScenesSeen, caseId) >= 0;

    /// <summary>This file with a case's long scene sat through.</summary>
    public PersonnelFile WithSceneSeen(string caseId) => HasSeenScene(caseId) ? this : this with { ScenesSeen = [.. ScenesSeen ?? [], caseId] };

    /// <summary>The hardest clearance a case has been closed at, or <see cref="CaseLadder.Never"/>.</summary>
    public int BestOf(string caseId) =>
        Cases.TryGetValue(caseId, out CaseRecord? record) ? Math.Clamp(record.BestClearance, CaseLadder.Never, CaseLadder.Clearances - 1) : CaseLadder.Never;

    /// <summary>The best time for a case at a clearance; 0 if it has never been closed at exactly that one.</summary>
    public float BestSeconds(string caseId, int clearance) =>
        clearance is >= 0 and < CaseLadder.Clearances && Cases.TryGetValue(caseId, out CaseRecord? record) && record.BestSeconds.Length == CaseLadder.Clearances
            ? record.BestSeconds[clearance]
            : 0f;

    /// <summary>The hardest clearance anything has been closed at, or <see cref="CaseLadder.Never"/>.</summary>
    public int HighestClearance => Cases.Count == 0 ? CaseLadder.Never : Cases.Values.Max(record => Math.Min(record.BestClearance, CaseLadder.Clearances - 1));

    /// <summary>This file with a case closed at a clearance, its time kept if it is the best there, and the time added to the field time.</summary>
    public PersonnelFile WithClosed(string caseId, int clearance, float seconds)
    {
        clearance = Math.Clamp(clearance, 0, CaseLadder.Clearances - 1);
        float[] best = Cases.TryGetValue(caseId, out CaseRecord? before) && before.BestSeconds.Length == CaseLadder.Clearances
            ? [.. before.BestSeconds]
            : new float[CaseLadder.Clearances];
        if (seconds > 0f && (best[clearance] <= 0f || seconds < best[clearance]))
        {
            best[clearance] = seconds;
        }

        CaseRecord after = (before ?? new CaseRecord()) with { BestClearance = CaseLadder.AfterClosing(BestOf(caseId), clearance), BestSeconds = best, Badges = before?.Badges ?? [], Found = before?.Found ?? [] };
        return this with { Cases = new Dictionary<string, CaseRecord>(Cases) { [caseId] = after }, FieldSeconds = FieldSeconds + MathF.Max(0f, seconds) };
    }

    /// <summary>Whether a badge has ever been earned on a case.</summary>
    public bool HasBadge(string caseId, BadgeKind badge) =>
        Cases.TryGetValue(caseId, out CaseRecord? record) && record.Badges is not null && Array.IndexOf(record.Badges, badge.ToString()) >= 0;

    /// <summary>Whether a thing has ever been brought back from a case.</summary>
    public bool HasFound(string caseId, string item) =>
        Cases.TryGetValue(caseId, out CaseRecord? record) && record.Found is not null && Array.IndexOf(record.Found, item) >= 0;

    /// <summary>
    /// This file with what a run brought back added to a case's. Like badges, only ever added. A case with
    /// no record yet (never closed) is left alone.
    /// </summary>
    public PersonnelFile WithFound(string caseId, IReadOnlyList<string> found)
    {
        if (found.Count == 0 || !Cases.TryGetValue(caseId, out CaseRecord? before))
        {
            return this;
        }

        List<string> held = [.. before.Found ?? []];
        foreach (string item in found)
        {
            if (!held.Contains(item))
            {
                held.Add(item);
            }
        }

        return this with { Cases = new Dictionary<string, CaseRecord>(Cases) { [caseId] = before with { Found = [.. held] } } };
    }

    /// <summary>
    /// This file with a choice of the story set as the latest run of a case made it (R34: whether Corvane
    /// was spared, whether Ellery lived). Unlike what is found, a choice is not only ever added: playing the
    /// case again and choosing otherwise changes it. It is kept among the case's found things under its
    /// name, there for yes and absent for no, so an old file reads as "no" and needs no new field.
    /// </summary>
    public PersonnelFile WithChoice(string caseId, string choice, bool made)
    {
        if (!Cases.TryGetValue(caseId, out CaseRecord? before) || HasFound(caseId, choice) == made)
        {
            return this;
        }

        List<string> held = [.. before.Found ?? []];
        if (made)
        {
            held.Add(choice);
        }
        else
        {
            held.Remove(choice);
        }

        return this with { Cases = new Dictionary<string, CaseRecord>(Cases) { [caseId] = before with { Found = [.. held] } } };
    }

    /// <summary>
    /// This file with a run's badges added to a case's. Badges are only ever added: a worse run later
    /// takes none away. A case with no record yet (never closed) is left alone.
    /// </summary>
    public PersonnelFile WithBadges(string caseId, IReadOnlyList<BadgeKind> earned)
    {
        if (earned.Count == 0 || !Cases.TryGetValue(caseId, out CaseRecord? before))
        {
            return this;
        }

        List<string> held = [.. before.Badges ?? []];
        foreach (BadgeKind badge in earned)
        {
            if (!held.Contains(badge.ToString()))
            {
                held.Add(badge.ToString());
            }
        }

        return this with { Cases = new Dictionary<string, CaseRecord>(Cases) { [caseId] = before with { Badges = [.. held] } } };
    }
}

/// <summary>
/// The save files on disk: three cards in a drawer. A save is written whole beside the old file, read back,
/// and only then put in its place, with the old one kept as <c>.bak</c>. A damaged file falls back to that
/// backup and says so. Nothing here throws.
/// </summary>
public sealed class FileCabinet(string folder)
{
    /// <summary>How many files there are.</summary>
    public const int Slots = 3;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>The folder the files are kept in.</summary>
    public string Folder { get; } = folder;

    /// <summary>The usual place: the user's own application data.</summary>
    public static FileCabinet Default() =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SilverSight", "files"));

    /// <summary>Where a slot's file is. Slots count from 0.</summary>
    public string PathOf(int slot) => Path.Combine(Folder, $"file{slot + 1}.json");

    /// <summary>Whether a slot has a file, or the backup of one.</summary>
    public bool Exists(int slot) => slot is >= 0 and < Slots && (File.Exists(PathOf(slot)) || File.Exists(PathOf(slot) + ".bak"));

    /// <summary>
    /// Reads a slot. Null if it is empty. If the file is damaged, the copy saved before it is read instead
    /// and <paramref name="note"/> says so; if that fails too, null and the note says the file is lost.
    /// </summary>
    public PersonnelFile? Load(int slot, out string note)
    {
        note = string.Empty;
        if (!Exists(slot))
        {
            return null;
        }

        if (Read(PathOf(slot)) is PersonnelFile file)
        {
            return file;
        }

        if (Read(PathOf(slot) + ".bak") is PersonnelFile backup)
        {
            note = $"File {slot + 1} was damaged. The copy saved before it was used.";
            return backup;
        }

        note = $"File {slot + 1} is damaged and can't be read.";
        return null;
    }

    /// <summary>Writes a slot. Returns false, with a reason, if it couldn't; the old file is then untouched.</summary>
    public bool Save(int slot, PersonnelFile file, out string problem)
    {
        problem = string.Empty;
        if (slot is < 0 or >= Slots)
        {
            problem = "There is no such file.";
            return false;
        }

        string path = PathOf(slot), fresh = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(fresh, JsonSerializer.Serialize(file, Json));
            if (Read(fresh) is null)
            {
                problem = "What was written couldn't be read back.";
                return false;
            }

            // Only a file that reads is worth keeping as the backup: a damaged one would replace a good copy.
            if (File.Exists(path) && Read(path) is not null)
            {
                File.Replace(fresh, path, path + ".bak");
            }
            else
            {
                File.Move(fresh, path, overwrite: true);
            }

            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            problem = $"File {slot + 1} couldn't be saved: {error.Message}";
            return false;
        }
    }

    /// <summary>Shreds a slot: the file and its backup. Shredded means gone.</summary>
    public bool Shred(int slot, out string problem)
    {
        problem = string.Empty;
        try
        {
            if (slot is >= 0 and < Slots)
            {
                File.Delete(PathOf(slot));
                File.Delete(PathOf(slot) + ".bak");
            }

            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            problem = $"File {slot + 1} couldn't be shredded: {error.Message}";
            return false;
        }
    }

    private static PersonnelFile? Read(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            PersonnelFile? read = JsonSerializer.Deserialize<PersonnelFile>(File.ReadAllText(path), Json);
            return read is { SchemaVersion: 1, Cases: not null } ? read : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
