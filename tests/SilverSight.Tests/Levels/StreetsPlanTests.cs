using System.Globalization;
using System.Numerics;
using System.Text;
using SilverSight.Game.Debug;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>STREETS' plan, drawn from the level itself so that it is never out of date (<c>artifacts/streets-plan.svg</c>), and the places the bench looks from.</summary>
public sealed class StreetsPlanTests
{
    private const float Scale = 7f, Margin = 20f, NorthEdge = -16f, WestEdge = -4f;

    [Fact]
    public void ThePlan_IsDrawnFromTheLevel()
    {
        LevelDef def = Streets.Build();
        StringBuilder svg = new();
        string F(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
        float X(float x) => Margin + (x - WestEdge) * Scale;
        float Y(float z) => Margin + (z - NorthEdge) * Scale;
        svg.AppendLine(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(X(136f))}\" height=\"{F(Y(184f))}\" font-family=\"sans-serif\" font-size=\"12\"><rect width=\"100%\" height=\"100%\" fill=\"#5a554e\"/>");
        foreach (RoomDef room in def.Rooms.Where(room => room.FloorY < 0.1f))
        {
            string fill = room.Id.StartsWith("park", StringComparison.Ordinal) ? "#7fa36a" : room.OpenSky ? "#cfc7b8" : "#e0b978";
            svg.AppendLine($"<polygon points=\"{string.Join(' ', room.Outline.Select(p => $"{F(X(p.X))},{F(Y(p.Y))}"))}\" fill=\"{fill}\"/>");
        }

        foreach (PropDef prop in def.Props.Where(prop => !prop.Scenery && prop.Min.Y < 1f))
        {
            svg.AppendLine($"<rect x=\"{F(X(prop.Min.X))}\" y=\"{F(Y(prop.Min.Z))}\" width=\"{F((prop.Max.X - prop.Min.X) * Scale)}\" height=\"{F((prop.Max.Z - prop.Min.Z) * Scale)}\" fill=\"#8a6f4d\"/>");
        }

        foreach (FigureDef figure in def.Figures.Where(figure => figure.Role == FigureRole.Civilian))
        {
            svg.AppendLine($"<circle cx=\"{F(X(figure.Position.X))}\" cy=\"{F(Y(figure.Position.Z))}\" r=\"3\" fill=\"#2d5f8a\"/>");
        }

        (float X, float Z)[] way = [.. StreetsRun.Street, .. StreetsRun.Market, .. StreetsRun.SquareByStreet, .. StreetsRun.Park, .. StreetsRun.Lanes];
        svg.AppendLine($"<polyline points=\"{string.Join(' ', way.Select(p => $"{F(X(p.X))},{F(Y(p.Z))}"))}\" fill=\"none\" stroke=\"#b03028\" stroke-width=\"2\" stroke-dasharray=\"6 4\"/>");
        (string Name, float X, float Z)[] names =
        [
            ("1 Registry Street", 8f, 2f), ("2 Arcade", 55f, 24f), ("Chemist", 55f, 30f), ("Market", 37f, 61f), ("Delivery yard, van 1", 70f, 47f), ("3 Tram square", 74f, 71f),
            ("Hardware", 83f, 110f), ("Van 2", 99f, 109f), ("4 Park", 60f, 130f), ("5 Back lanes", 16f, 160f), ("Café", 40f, 153f), ("Van 3", 15f, 126f), ("6 Building, helipad", 0f, 98f),
        ];
        foreach ((string name, float x, float z) in names)
        {
            svg.AppendLine($"<text x=\"{F(X(x))}\" y=\"{F(Y(z))}\" fill=\"#111\" stroke=\"#fff\" stroke-width=\"3\" paint-order=\"stroke\">{name}</text>");
        }

        svg.AppendLine("</svg>");
        string folder = Path.Combine(RepoPaths.Root, "artifacts");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "streets-plan.svg"), svg.ToString());
        Assert.True(way.Length > 20);
    }

    [Fact]
    public void EveryBenchView_IsInsideARoomOfTheLevel()
    {
        Level level = StreetsRun.Build();
        Assert.Same(BenchRun.StreetsViews, BenchRun.ViewsOf(Streets.Bay));
        Assert.Same(BenchRun.RigViews, BenchRun.ViewsOf(null));
        Assert.All(BenchRun.StreetsViews, view => Assert.True(level.FindRoom(new Vector3(view.Eye.X, view.Eye.Y, view.Eye.Z), -1) >= 0, view.Name));
    }
}
