using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A player for WORKSHOP with everyone in the level (R34; it replaces R32's <c>WorkshopRun</c>). It walks
/// planned routes from errand to errand and stops to fight whenever one of them is in sight. It fights
/// in one of two ways. With a <see cref="BotSkill"/> it really fights: a <see cref="FighterBot"/> takes
/// over and shoots with the gun in its hands, it is shot back at, it runs out of rounds, and it dies.
/// With a yardstick (seconds a man has sight of it before he goes down, as SAFEHOUSE's review measured)
/// it is kept alive, and says how the time is spent and not whether a person would win. Either way it
/// sorts the siege's seconds three ways (fighting, on an errand, nothing to do) and keeps the longest
/// single stretch with nothing to do, which is what "mostly waiting" was.
/// </summary>
internal sealed class WorkshopFight(GameSim sim, Level level, BotSkill? skill, uint seed, float yardstick = 0f)
{
    /// <summary>Seconds a man has sight of the yardstick player before he is put down: a quick hand, and a slower one.</summary>
    public const float QuickHandSeconds = 2f, SlowHandSeconds = 5f;

    private const float Step = 1f / 60f, Arrived = 0.3f, MaxTurnPerStep = 0.25f;

    private readonly RoutePlanner _planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
    private readonly RoutePath _path = new();
    private readonly float[] _seen = new float[sim.Guards.All.Count];
    private FighterBot? _bot;
    private long _steps;
    private bool _onErrand;
    private float _idleRun;

    /// <summary>Seconds of the siege with one of them in plain sight.</summary>
    public float Fighting { get; private set; }

    /// <summary>Seconds of the siege on an errand with nobody in sight.</summary>
    public float Errands { get; private set; }

    /// <summary>Seconds of the siege with no errand in hand and nobody in sight.</summary>
    public float Idle { get; private set; }

    /// <summary>The longest single stretch of the siege with nothing to do, in seconds.</summary>
    public float LongestIdle { get; private set; }

    /// <summary>Whether it tries any shut door it walks up to. Off while it works beside a gate it means to leave shut.</summary>
    public bool OpensDoors { get; set; } = true;

    /// <summary>What the screen said, with the second it said it.</summary>
    public List<string> Said { get; } = [];

    /// <summary>What was spoken, as the story's lines.</summary>
    public List<string> Spoken { get; } = [];

    /// <summary>How many of each kind of trap went off (by <see cref="TrapKind"/>).</summary>
    public int[] Sprung { get; } = new int[4];

    /// <summary>How many men the yardstick put down (not a trap, and not a bot's shooting).</summary>
    public int Met { get; private set; }

    /// <summary>The longest anyone stood over Quill, in seconds: at <see cref="SilverSight.Sim.Levels.Workshop.QuillSeconds"/> he is dead.</summary>
    public float QuillHeld { get; private set; }

    /// <summary>
    /// Set while it runs for the medicine chest: below <see cref="FleeBelow"/> of health and armour together
    /// it breaks off whatever fight it is in and goes, as anyone would, and fights again when patched up.
    /// </summary>
    public bool Fleeing { get; set; }

    /// <inheritdoc cref="Fleeing"/>
    public const float FleeBelow = 70f;

    /// <summary>The gun a mortal player fights with when it can.</summary>
    public const string Rifle = "kolt_varga_74";

    /// <summary>True while any of the men who have come for Quill is on his feet in the level.</summary>
    public bool SnatchersUp()
    {
        int[] waves = level.Def.Snatch?.Waves ?? [];
        foreach (GuardState guard in sim.Guards.All)
        {
            FigureState body = sim.Figures.States[guard.Figure];
            if (Array.IndexOf(waves, guard.Wave) >= 0 && !body.IsDown && !body.Absent && guard.Mind is not (GuardMind.Reserve or GuardMind.Down))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True for a player who really fights and can die.</summary>
    public bool Mortal => yardstick <= 0f;

    /// <summary>True when the gun in hand has under a magazine and a half left.</summary>
    public bool Low => Mortal && sim.Weapons.Current is { } gun && gun.Magazine + gun.Reserve < gun.Definition.MagazineSize * 3 / 2;

    /// <summary>Where the nearest gun lying on the ground is, if there is one within a short walk on this floor.</summary>
    public Vector3? NearestGun(float within = 30f)
    {
        Vector3? nearest = null;
        float best = within * within;
        foreach (LooseGun gun in sim.Guards.LooseGuns)
        {
            float distance = Vector3.DistanceSquared(gun.Position, sim.Player.Position);
            if (gun.There && distance < best && MathF.Abs(gun.Position.Y - sim.Player.Position.Y) < 0.5f)
            {
                (nearest, best) = (gun.Position, distance);
            }
        }

        return nearest;
    }

    /// <summary>The nearest vest still lying in the level, or null.</summary>
    public ItemDef? NearestVest()
    {
        ItemDef? nearest = null;
        float best = float.MaxValue;
        for (int i = 0; i < level.Def.Items.Count; i++)
        {
            ItemDef item = level.Def.Items[i];
            float distance = Vector3.DistanceSquared(item.Position, sim.Player.Position);
            if (item.Kind == ItemKind.Armour && !sim.Devices.ItemTaken[i] && distance < best)
            {
                (nearest, best) = (item, distance);
            }
        }

        return nearest;
    }

    /// <summary>Takes a gun in hand to fight with: from then on a mortal player shoots whoever it sees.</summary>
    public void Arm(string gun)
    {
        int slot = sim.Weapons.SlotOf(gun);
        if (slot >= 0 && skill is not null && Mortal && _gun != gun)
        {
            _gun = gun;
            _bot = new FighterBot(sim, skill, seed, weapon: slot + 1);
        }
    }

    private string _gun = string.Empty;
    private int _quill = -1;

    /// <summary>True when the rifle has under three magazines for it: worth walking over one of theirs.</summary>
    public bool CouldUseRounds => Mortal && sim.Weapons.SlotOf(Rifle) is >= 0 and int rifle && sim.Weapons.Slots[rifle].Reserve < 90;

    /// <summary>True while there is a fight to stand and have: one of them in the bot's sight, or one with sight of the yardstick player.</summary>
    private bool InFight()
    {
        if (Mortal)
        {
            // Badly hurt and told to run for it, it does not stand and trade shots on the way.
            return _bot is not null && _bot.SeesSomeone && !Fleeing;
        }

        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            if (InSight(i))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether a man is one the yardstick player is fighting: on his feet, and either he has sight of
    /// the player or the player has a clear line to him within a rifle's fair reach. (The second is
    /// for a man who has come for Quill and is not looking at the player at all.)
    /// </summary>
    private bool InSight(int index)
    {
        GuardState guard = sim.Guards.All[index];
        FigureState body = sim.Figures.States[guard.Figure];
        if (body.IsDown || body.Absent || guard.Mind is GuardMind.Reserve or GuardMind.Down)
        {
            return false;
        }

        Vector3 chest = body.Position + Vector3.UnitY * 1.15f;
        return guard.SeesPlayer
            || (Vector3.DistanceSquared(chest, sim.ViewEye) < YardstickSightMetres * YardstickSightMetres && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room));
    }

    /// <summary>How far off the yardstick player takes on a man who is not looking at it, in metres.</summary>
    public const float YardstickSightMetres = 30f;

    /// <summary>One step: the fight if there is one, the given command if not; then the count.</summary>
    public void StepOnce(PlayerCommand command)
    {
        if (sim.PlayerDead)
        {
            return;
        }

        // The rifle whenever there is anything for it (theirs, picked up, feed it); and with a gun that
        // has nothing left in it or for it, whatever else is carried that has.
        if (_bot is not null && sim.Weapons.Current?.Definition.Id != Rifle && sim.Weapons.SlotOf(Rifle) is >= 0 and int rifle
            && sim.Weapons.Slots[rifle].Magazine + sim.Weapons.Slots[rifle].Reserve > 0)
        {
            Arm(Rifle);
        }
        else if (_bot is not null && sim.Weapons.Current is { Magazine: 0, Reserve: 0 })
        {
            foreach (WeaponSlot slot in sim.Weapons.Slots)
            {
                if (slot.Magazine + slot.Reserve > 0 && slot.Definition.Damage > 0f && slot != sim.Weapons.Current)
                {
                    Arm(slot.Definition.Id);
                    break;
                }
            }
        }

        QuillHeld = MathF.Max(QuillHeld, sim.SnatchHeldSeconds);
        bool siege = !sim.SiegeOver;
        bool fight = InFight();
        if (fight)
        {
            command = Mortal ? _bot!.Next() : PlayerCommand.Idle;
        }
        else if (sim.Weapons.Current is { Magazine: 0, Reserve: > 0 } && _steps % 2 == 0)
        {
            command = command with { Buttons = command.Buttons | CommandButtons.Reload };
        }

        _steps++;
        _quill = _quill >= 0 ? _quill : Enumerable.Range(0, level.Figures.Count).FirstOrDefault(i => level.Figures[i].Def.Id == SilverSight.Sim.Levels.Workshop.Quill, -1);
        float quillBefore = _quill >= 0 ? sim.Figures.States[_quill].Health : 0f;
        int shotsBefore = sim.Guards.Shots.Count;
        sim.Step(command, Step);
        if (_quill >= 0 && sim.Figures.States[_quill].Health < quillBefore - 0.5f)
        {
            Said.Add($"{sim.Seconds,5:0.0} s  (Quill hurt {quillBefore - sim.Figures.States[_quill].Health:0}, to {sim.Figures.States[_quill].Health:0}; at {sim.Figures.States[_quill].Position}; player at {sim.Player.Position} firing {(command.Buttons & CommandButtons.Fire) != 0}; blasts {sim.Explosions})");
        }
        if (!Mortal)
        {
            sim.Vitals.Heal(100f);
            for (int i = 0; i < _seen.Length; i++)
            {
                if (!InSight(i))
                {
                    continue;
                }

                _seen[i] += Step;
                if (_seen[i] >= yardstick)
                {
                    sim.Figures.Hurt(sim.Guards.All[i].Figure, 10000f, sim.Seconds, sim.Events);
                    Met++;
                }
            }
        }

        foreach (SimEvent e in sim.Events)
        {
            if (e.Kind == SimEventKind.TrapSprung && e.Detail >= 0 && e.Detail < Sprung.Length)
            {
                Sprung[e.Detail]++;
            }
        }

        foreach (string message in sim.Messages)
        {
            if (!message.StartsWith("YOUR SHOT", StringComparison.Ordinal))
            {
                Said.Add($"{sim.Seconds,5:0.0} s  {message}");
            }
        }

        foreach (SpokenLine line in sim.Guards.Spoken)
        {
            if (line.Story)
            {
                Spoken.Add(line.Text);
            }
        }

        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Guards.Spoken.Clear();
        if (!siege)
        {
            return;
        }

        Fighting += fight ? Step : 0f;
        Errands += !fight && _onErrand ? Step : 0f;
        if (!fight && !_onErrand)
        {
            Idle += Step;
            _idleRun += Step;
            LongestIdle = MathF.Max(LongestIdle, _idleRun);
        }
        else
        {
            _idleRun = 0f;
        }
    }

    /// <summary>Stands with nothing to do (fighting whoever shows) for some seconds, or until something is so.</summary>
    public void Wait(float seconds, Func<bool>? until = null, bool errand = false)
    {
        _onErrand = errand;
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true && !sim.PlayerDead; i++)
        {
            StepOnce(PlayerCommand.Idle);
        }

        _onErrand = false;
    }

    /// <summary>Turns to face a point and holds Use on whatever is there until something is so, as part of an errand. A fight breaks it off and it starts again.</summary>
    public bool Work(Vector3 point, float seconds, Func<bool> done)
    {
        _onErrand = true;
        for (int tries = 0; tries < 8 && !done() && !sim.PlayerDead; tries++)
        {
            Vector3 to = point - sim.Player.Position;
            StepOnce(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), LookPitch = -sim.Player.Pitch });
            StepOnce(PlayerCommand.Idle);
            for (int i = 0; i < seconds * 60f && !done() && !sim.PlayerDead; i++)
            {
                bool fought = InFight();
                StepOnce(PlayerCommand.Idle with { Buttons = CommandButtons.Use });
                if (fought)
                {
                    break;
                }
            }

            StepOnce(PlayerCommand.Idle);
        }

        _onErrand = false;
        return done();
    }

    /// <summary>Faces a wall button and presses Use on it again and again until something is so, as part of an errand. A fight breaks it off.</summary>
    public bool Press(Vector3 point, float seconds, Func<bool> done)
    {
        _onErrand = true;
        Vector3 to = point - sim.Player.Eye;
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
        float pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) - sim.Player.Pitch;
        StepOnce(PlayerCommand.Idle with { LookYaw = yaw, LookPitch = pitch });
        for (int i = 0; i < seconds * 60f && !done() && !sim.PlayerDead && !InFight(); i++)
        {
            StepOnce(PlayerCommand.Idle with { Buttons = i % 12 < 6 ? CommandButtons.Use : CommandButtons.None });
        }

        // The view level again, for the walk back.
        StepOnce(PlayerCommand.Idle with { LookPitch = -sim.Player.Pitch });

        _onErrand = false;
        return done();
    }

    /// <summary>Walks to a place by the planner's route, fighting whoever shows. False if it could not get there in the time, or died.</summary>
    public bool Go(Vector3 to, string room, float seconds = 150f, bool errand = true)
    {
        _onErrand = errand;
        float left = seconds;
        int failed = 0;
        while (left > 0f && failed < 8 && !sim.PlayerDead)
        {
            if (!_planner.Plan(sim.Player.Position, sim.Player.Room, to, level.RoomIndex(room), _path))
            {
                failed++;
                StepOnce(PlayerCommand.Idle);
                left -= Step;
                continue;
            }

            bool again = false;
            for (int i = 0; i < _path.Count && !again && !sim.PlayerDead; i++)
            {
                Vector3 point = _path.Point(i);
                float leg = 0f;
                while (!sim.PlayerDead)
                {
                    Vector2 off = new(point.X - sim.Player.Position.X, point.Z - sim.Player.Position.Z);
                    if (off.Length() < Arrived)
                    {
                        break;
                    }

                    if (leg > 10f || left <= 0f)
                    {
                        again = true;
                        failed++;
                        break;
                    }

                    if (InFight())
                    {
                        // A fight moves the feet and the view: plan afresh when it is over.
                        StepOnce(PlayerCommand.Idle);
                        left -= Step;
                        again = Mortal;
                        continue;
                    }

                    if (again)
                    {
                        break;
                    }

                    float turnTo = MathF.IEEERemainder(MathF.Atan2(-off.X, -off.Y) - sim.Player.Yaw, MathF.Tau);
                    CommandButtons buttons = CommandButtons.None;
                    int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
                    if (OpensDoors && door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
                    {
                        buttons |= CommandButtons.Use;
                    }

                    // Level the view again after a fight on the stairs or under the hatch.
                    float tilt = Math.Clamp(-sim.Player.Pitch, -MaxTurnPerStep, MaxTurnPerStep);
                    StepOnce(new PlayerCommand(MathF.Abs(turnTo) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(turnTo, -MaxTurnPerStep, MaxTurnPerStep), tilt, buttons));
                    leg += Step;
                    left -= Step;
                }
            }

            if (!again && !sim.PlayerDead)
            {
                _onErrand = false;
                return true;
            }
        }

        _onErrand = false;
        return false;
    }
}
