using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A scripted player for PRISON: walks a list of points (stairs included), turns to face a point,
/// holds Use, presses a button. It sends the plain commands a person would.
/// </summary>
internal sealed class PrisonRun(GameSim sim)
{
    private const float Step = PrisonTests.Step;
    private readonly WalkerBot _bot = new(sim);

    public string Room => _bot.Room;

    /// <summary>Walks through each point in turn. Fails the test, saying where, if one is not reached.</summary>
    public void Walk(params (float X, float Z)[] points)
    {
        foreach ((float x, float z) in points)
        {
            Assert.True(_bot.WalkTo(x, z, seconds: 30f), $"Stopped short of ({x}, {z}) at {sim.Player.Position} in {Room}: health {sim.Vitals.Health:0}, last said: {string.Join(" / ", sim.Messages.TakeLast(3))}.");
        }
    }

    /// <summary>Goes to a point crouched, as someone creeping would. True if it got there.</summary>
    public bool CreepTo(float x, float z) => _bot.WalkTo(x, z, CommandButtons.Crouch, seconds: 40f);

    public void Face(float x, float z)
    {
        for (int i = 0; i < 160; i++)
        {
            Vector2 to = new Vector2(x, z) - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
            float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
            if (MathF.Abs(off) < 0.02f)
            {
                break;
            }

            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), Step);
        }
    }

    /// <summary>Turns to face a plan point, then holds Use until a condition holds or time runs out.</summary>
    public void UseAt(float x, float z, float seconds, Func<bool> until)
    {
        Face(x, z);
        for (int i = 0; i < seconds * 60f && !until(); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        }

        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(until(), $"Use at ({x}, {z}) did nothing in {seconds} s, from {sim.Player.Position} in {Room}. Prompt: '{sim.Devices.Prompt.Text}' / '{sim.People.Prompt.Text}'. Last said: {string.Join(" / ", sim.Messages.TakeLast(3))}.");
    }

    public void Press(CommandButtons button)
    {
        sim.Step(PlayerCommand.Idle with { Buttons = button }, Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    public void Wait(float seconds, Func<bool>? until = null) => PrisonTests.Run(sim, seconds, until);

    /// <summary>
    /// Takes every contractor but those named out of the level before it starts, the parties and the
    /// men an alarm would bring as well: gone, and counted as nobody's doing.
    /// </summary>
    public static void SendAway(GameSim sim, params string[] keep)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            if (Array.IndexOf(keep, guard.Id) >= 0)
            {
                continue;
            }

            sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    /// <summary>Puts someone down where they stand, as nobody's doing: what they carried lies beside them.</summary>
    public static void PutDown(GameSim sim, string id)
    {
        int figure = PrisonTests.Figure(sim.Level, id);
        sim.Mission.NoteGuardHit(figure, sim.Tick + 1);
        sim.Figures.Hurt(figure, 1000f, sim.Seconds, sim.Events);
    }

    /// <summary>The first move of the mission: up behind whoever brought the meal, a blow, and over them for what they carried.</summary>
    public void TakeTheMealGuard()
    {
        int guard = PrisonTests.Figure(sim.Level, SilverSight.Sim.Levels.Prison.MealGuard);

        // They open the door, come in and set the meal down: wait in the corner until their back is turned.
        Vector3 shelf = new(SilverSight.Sim.Levels.Prison.MealShelf.X, sim.Player.Position.Y, SilverSight.Sim.Levels.Prison.MealShelf.Y);
        Wait(12f, () => Vector3.Distance(sim.Figures.States[guard].Position, shelf) < 0.5f);
        Assert.True(Vector3.Distance(sim.Figures.States[guard].Position, shelf) < 0.5f, $"The meal guard never came in: at {sim.Figures.States[guard].Position}.");
        Assert.True(sim.Vitals.Health > 99f, $"The meal guard saw the prisoner in the corner and fired: health {sim.Vitals.Health:0}.");
        Wait(0.6f);
        Assert.True(_bot.WalkTo(shelf.X - 0.2f, shelf.Z + 1.2f, CommandButtons.Crouch, seconds: 12f), $"Could not come up behind the meal guard: at {sim.Player.Position}.");
        Face(shelf.X, shelf.Z);
        Press(CommandButtons.Fire);
        Wait(1.2f, () => sim.Figures.States[guard].IsDown);
        Assert.True(sim.Figures.States[guard].IsDown, $"A blow from behind did not put the meal guard down: his health {sim.Figures.States[guard].Health:0}, yours {sim.Vitals.Health:0}.");
        Wait(0.8f);
        Walk((shelf.X, shelf.Z + 0.4f), (shelf.X, shelf.Z - 0.1f), (shelf.X - 0.1f, shelf.Z + 1f));
    }
}
