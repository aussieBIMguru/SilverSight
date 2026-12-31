using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight;

// Starting a bay, starting it again, and swapping day for night: every way the sim is replaced. Each goes
// through UseSim, so nothing that listened to the old sim carries its state into the new one.
public sealed partial class GameHost
{
    /// <summary>Seconds run before the first frame when a gun is picked on the command line, so it is up and ready.</summary>
    private const float WeaponPickSeconds = 1.2f;

    /// <summary>Builds the rig for the bay, time of day and number of guards now set, and reports any trouble.</summary>
    private Level BuildRig()
    {
        List<string> problems = [];
        if (_options.LevelName is string name)
        {
            // A level from a file, by name. If it can't be read the rig is played instead, and the reason said.
            if (SilverSight.Game.Design.LevelFiles.Default().Load(name, problems) is LevelDef designed)
            {
                Level custom = Level.Build(designed);
                foreach (string problem in custom.Problems)
                {
                    Console.WriteLine($"Level problem: {problem}");
                }

                return custom;
            }

            Console.WriteLine($"Couldn't play the level '{name}': {string.Join(" ", problems)} Playing the rig instead.");
            problems.Clear();
        }

        Level level = Bays.BuildRig(_options.Bay, _time, _options.MaxGuards, problems);
        foreach (string problem in problems)
        {
            Console.WriteLine($"Level problem: {problem}");
        }

        return level;
    }

    /// <summary>A fresh sim at the bay's start, set up as the command line asked.</summary>
    private GameSim NewSim()
    {
        GameSim sim = _options.At is ViewPlacement at
            ? Bays.NewSimAt(_level, _options.Bay, Difficulty.Find(_options.Difficulty), at.Position, Microsoft.Xna.Framework.MathHelper.ToRadians(at.YawDegrees))
            : Bays.NewSim(_level, _options.Bay, Difficulty.Find(_options.Difficulty), Bays.SeedFor(_level, repeatable: _options.SmokePath is not null || _options.BenchPath is not null));
        ApplyStartOptions(sim, _options);
        return sim;
    }

    /// <summary>
    /// Puts a new sim in place of the one that was playing. The picture is rebuilt for it, and the HUD and
    /// the sound forget what they knew: an alarm that was ringing, a line on screen, a terminal's menu.
    /// </summary>
    private void UseSim(GameSim sim)
    {
        _sim = sim;
        _sim.CaptureSeenBefore = _flow?.SceneSeen == true;
        _results = null;
        _hud.Reset();
        _sounds?.Reset();
        _spectatorRoom = -1;
        _sceneClock.ForceRefresh();
        if (_worldEffect is not null && _textures is not null)
        {
            _presenter?.Dispose();
            _presenter = new GamePresenter(GraphicsDevice, _worldEffect, _sim, _textures);
        }
    }

    /// <summary>After dying: the bay starts again from the top, at once.</summary>
    private void RestartBay()
    {
        _level = BuildRig();
        UseSim(NewSim());
    }

    /// <summary>
    /// Debug: swaps day for night or back. The rig is rebuilt and the sim starts afresh where the player stands,
    /// so doors, lamps, guns and guards all go back to how they began.
    /// </summary>
    private void SwitchTimeOfDay()
    {
        _time = _time == RigTime.Day ? RigTime.Night : RigTime.Day;
        _level = BuildRig();
        UseSim(Bays.NewSimAt(_level, _options.Bay, Difficulty.Find(_options.Difficulty), _sim.Player.Position, _sim.Player.Yaw));
    }

    /// <summary>
    /// Starts a bay from the top, with the difficulty and time of day now set, and goes back to the game.
    /// A name with no such bay starts at the rig's usual place.
    /// </summary>
    private void StartBay(string? bay)
    {
        _options = _options with { Bay = bay };
        if (_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        // The rig is rebuilt first: who is on it depends on the bay.
        RestartBay();
        _paused = false;
    }

    /// <summary>Sets a sim up as the command line asked, before its first frame: doors, lamps, gun, clock.</summary>
    private void ApplyStartOptions(GameSim sim, LaunchOptions options)
    {
        if (options.DoorsOpen)
        {
            Array.Fill(sim.State.DoorOpen, 1f);
        }

        foreach (string lampId in options.BreakLamps)
        {
            int lamp = FindLamp(sim.Level, lampId);
            if (lamp < 0 || !sim.BreakLamp(lamp))
            {
                Console.WriteLine($"There is no lamp '{lampId}' to break.");
            }
        }

        sim.Guards.Frozen = options.FreezeGuards;
        if (options.Frighten)
        {
            sim.People.FrightenAllForPicture();
        }

        // Side on to the player, each further off than the last.
        for (int i = 0; i < options.Drop.Count; i++)
        {
            float ahead = 3f + i;
            System.Numerics.Vector3 way = new(-MathF.Sin(sim.Player.Yaw), 0f, -MathF.Cos(sim.Player.Yaw));
            sim.Guards.LayGunForPicture(options.Drop[i], sim.Player.Position + way * ahead, sim.Player.Yaw + MathF.PI / 2f);
        }

        // A contact sheet: each guard held in one moment of a named clip.
        for (int i = 0; i < options.Clips.Count && i < sim.Guards.All.Count; i++)
        {
            sim.Guards.HoldForPicture(i, SilverSight.Sim.Bodies.Poses.Find(options.Clips[i]), options.ClipAt);
        }

        float stepSeconds = (float)_clock.StepSeconds;
        float runFor = options.StartSeconds;
        if (options.Weapon > 0)
        {
            sim.Step(PlayerCommand.Idle with { SelectWeapon = options.Weapon }, stepSeconds);
            runFor = MathF.Max(runFor, WeaponPickSeconds);
        }

        if (options.At is ViewPlacement { PitchDegrees: not 0f } tilted)
        {
            sim.Step(PlayerCommand.Idle with { LookPitch = Microsoft.Xna.Framework.MathHelper.ToRadians(tilted.PitchDegrees) }, stepSeconds);
        }

        // A mission part-way through: each device dealt with as a person would have, one after another.
        foreach (string id in options.Worked)
        {
            if (!sim.WorkForPicture(id))
            {
                Console.WriteLine($"There is no device, test or objective '{id}' to work.");
            }

            // Nobody is to see anything between one guard's going and the next's.
            for (int i = 0; i < 6 && !IsGuard(sim, id); i++)
            {
                sim.Step(PlayerCommand.Idle, stepSeconds);
            }
        }

        // Run the clock on, so a picture can catch a searchlight mid-sweep or a gun already raised.
        // Any buttons held are held through it: --hold fire --time 3 is three seconds after a shot.
        PlayerCommand held = PlayerCommand.Idle with { Buttons = options.Hold, Move = options.Forward ? System.Numerics.Vector2.UnitY : System.Numerics.Vector2.Zero };
        int steps = (int)(runFor / stepSeconds);
        for (int i = 0; i < steps; i++)
        {
            if (options.Worked.Count > 0 && (steps - i) * stepSeconds > LastMomentSeconds)
            {
                // Only the last moment's explosions, landings and lines are for the picture, not a minute's at once.
                sim.Events.RemoveAll(one => one.Kind is SimEventKind.Explosion or SimEventKind.RockFell or SimEventKind.Rumble or SimEventKind.Tracer or SimEventKind.GasVented);
                sim.Messages.Clear();
            }

            float at = i * stepSeconds;
            bool tapping = at >= options.TapAt && at < options.TapAt + TapSeconds;
            PlayerCommand now = at >= options.HoldFrom ? held : held with { Buttons = CommandButtons.None };
            sim.Step(tapping ? now with { Buttons = now.Buttons | options.Tap } : now, stepSeconds);
            if (options.Unhurt)
            {
                sim.Vitals.Heal(100f);
            }
        }
    }

    private static bool IsGuard(GameSim sim, string id) => sim.Guards.All.Any(guard => guard.Id == id);

    /// <summary>How long a tapped button is down, in seconds.</summary>
    private const float TapSeconds = 0.1f;

    /// <summary>How much of what happened before the first frame a picture of a mission part-way through still shows.</summary>
    private const float LastMomentSeconds = 0.25f;

    private static int FindLamp(Level level, string id)
    {
        for (int i = 0; i < level.Lamps.Count; i++)
        {
            if (level.Lamps[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
