using System.Numerics;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Explosions (R8): damage that falls away with distance and is stopped by walls, to you, to guards, to lamps,
// glass, devices and generators; fuel drums that take their neighbours with them a moment later.
public sealed partial class GameSim
{
    /// <summary>How far a fuel drum's blast reaches, and what it does at its centre.</summary>
    public const float DrumRadius = 5f;

    /// <inheritdoc cref="DrumRadius"/>
    public const float DrumDamage = 170f;

    /// <summary>A crate bursting: how far it reaches, the most it hurts, and how far it is heard. Small: it is splinters, not fuel. First guesses.</summary>
    public const float CrateRadius = 1.6f;

    /// <inheritdoc cref="CrateRadius"/>
    public const float CrateDamage = 18f;

    /// <inheritdoc cref="CrateRadius"/>
    public const float CrateNoiseMetres = 22f;

    /// <summary>Seconds between a blast reaching a fuel drum and the drum going up: a chain is heard as a chain.</summary>
    public const float ChainSeconds = 0.18f;

    /// <summary>How far an explosion is heard by guards, in metres.</summary>
    public const float BlastNoiseMetres = 90f;

    /// <summary>
    /// An alarm button blowing up: how far it reaches, what it does at its centre, and how far guards hear
    /// it. Small: it is a box of wiring, not a bomb. First guesses.
    /// </summary>
    public const float AlarmBlastRadius = 1.6f;

    /// <inheritdoc cref="AlarmBlastRadius"/>
    public const float AlarmBlastDamage = 60f;

    /// <inheritdoc cref="AlarmBlastRadius"/>
    public const float AlarmBlastNoiseMetres = 25f;

    /// <summary>How far the spark lights when an alarm button takes a bullet and survives it, in metres.</summary>
    public const float AlarmSparkRadius = 2.5f;

    /// <summary>The share of a blast's radius within which lamps break.</summary>
    private const float LampBlastShare = 0.8f;

    private readonly List<(Blast Blast, float In)> _chain = new(8);
    private CommandButtons _previousGadget;

    private bool _detonatorPressed;

    /// <summary>
    /// The detonator's switch is thrown: every charge waiting for it goes off at the next step. It is
    /// ready again at once; with nothing set it says so.
    /// </summary>
    private void UseDetonator()
    {
        Weapons.SetUses(Arsenal.Detonator.Id, 1);
        if (PlayerDead)
        {
            return;
        }

        if (Devices.ChargesWaiting == 0)
        {
            Messages.Add("NO CHARGE IS SET");
            return;
        }

        _detonatorPressed = true;
    }

    /// <summary>Explosions so far. For tests, and for anything that counts them.</summary>
    public int Explosions { get; private set; }

    /// <summary>Sets off an explosion here and now.</summary>
    public void Explode(Vector3 position, float radius, float damage, bool planted = false)
    {
        int room = Level.FindRoom(position + Vector3.UnitY * 0.1f, Player.Room);
        if (room >= 0)
        {
            Explode(new Blast(position, room, radius, damage) { Planted = planted });
        }
    }

    /// <summary>One step of everything explosive: fuses and the detonator, new blasts, and drums waiting their turn.</summary>
    private void StepBlasts(in PlayerCommand input, float stepSeconds)
    {
        // The detonator in the hand, or (where no detonator is carried) the Gadget button as before.
        bool key = Weapons.SlotOf(Arsenal.Detonator.Id) < 0 && input.IsHeld(CommandButtons.Gadget) && (_previousGadget & CommandButtons.Gadget) == 0;
        bool detonate = key || _detonatorPressed;
        _detonatorPressed = false;
        _previousGadget = input.Buttons;
        Devices.StepPlanted(stepSeconds, detonate, Events, Messages);
        for (int i = 0; i < Devices.PendingBlasts.Count; i++)
        {
            Explode(Devices.PendingBlasts[i]);
        }

        Devices.PendingBlasts.Clear();
        for (int i = _chain.Count - 1; i >= 0; i--)
        {
            (Blast blast, float wait) = _chain[i];
            wait -= stepSeconds;
            if (wait > 0f)
            {
                _chain[i] = (blast, wait);
                continue;
            }

            _chain.RemoveAt(i);
            Explode(blast);
        }
    }

    /// <summary>
    /// An explosion. Everything within its radius that it has a clear line to takes damage that falls away
    /// to nothing at the edge: the player, guards, lamps, panes of glass, devices. Fuel drums in reach go up
    /// a moment later. Every guard for a long way hears it.
    /// </summary>
    /// <param name="blast">Where, how far and how hard.</param>
    /// <param name="noiseMetres">How far guards hear it.</param>
    private void Explode(in Blast blast, float noiseMetres = BlastNoiseMetres)
    {
        Explosions++;
        Harm before = Blame(blast.ByGuard || blast.ByPlace ? default : new Harm(HarmKind.Blast, blast.By ?? string.Empty, Explosions));
        if (!blast.ByGuard)
        {
            NoteLoudBlast(blast.Room);
        }

        Events.Add(new SimEvent(SimEventKind.Explosion, -1, blast.Position, blast.Radius));
        Flash(blast.Position + Vector3.UnitY * 0.5f, blast.Radius * 2f);
        LoseThePlane();
        Guards.OnNoise(blast.Position, blast.Room, noiseMetres, gunshot: true);
        Devices.OnNoise(blast.Position, blast.Room, noiseMetres);
        People.OnGunshot(blast.Position);

        Vector3 chest = Player.Position + Vector3.UnitY * (Player.Height * 0.6f);
        if (!PlayerDead && Felt(blast, chest, out float share))
        {
            Vector3 towards = blast.Position - chest;
            HurtPlayer(blast.Damage * share * Difficulty.BlastToYou, towards.LengthSquared() > 1e-6f ? Vector3.Normalize(towards) : Vector3.UnitY, chest, cause: DeathCauses.Blast);
        }

        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState figure = Figures.States[i];
            if (!figure.IsDown && !figure.Absent && !(blast.ByGuard && (StandoffSpares(i) || JailbreakSpares(i))) && Felt(blast, figure.Position + Vector3.UnitY, out float felt)
                && !(i == PartnerFigure && (!blast.ByGuard || PartnerSpares(i))))
            {
                if (blast.ByGuard)
                {
                    // As with his bullets: whoever it hurts, the player did not do it.
                    Mission.NoteGuardHit(i, Tick);
                }

                bool died = Figures.Hurt(i, blast.Damage * felt, Seconds, Events);
                Guards.OnBlast(i, blast.Position, died, Events);
            }
        }

        for (int i = 0; i < Level.Lamps.Count; i++)
        {
            Vector3 at = Level.Lamps[i].Def.Position;
            if (State.LampLit[i] && Vector3.Distance(at, blast.Position) < blast.Radius * LampBlastShare && Felt(blast, at - Vector3.UnitY * 0.15f, out _))
            {
                BreakLamp(i);
            }
        }

        BlastTanks(blast);
        BlastDroneGuns(blast);
        BlastSleds(blast);
        for (int i = 0; i < Level.Props.Count; i++)
        {
            PropDef prop = Level.Props[i].Def;
            Vector3 middle = (prop.Min + prop.Max) / 2f;
            if (IsFuel(i))
            {
                if (!State.PropGone[i] && ReachesThing(blast, middle))
                {
                    StrikeFuel(i, byPlayer: !blast.ByGuard && !blast.ByPlace);
                }

                continue;
            }

            if (State.PropGone[i] || IsTank(i) || IsBrokenIce(prop.Id) || prop.OneWay || (prop.Scenery && SpeedboatDef.Hides(Level.Def, prop.Id)) || !(prop.Glass || prop.Explosive || prop.Breaks > 0) || !ReachesThing(blast, middle))
            {
                continue;
            }

            if (blast.ByGuard && prop.Breaks >= LevelBuilder.BarrierShots)
            {
                // What only a blast shifts is there for the player to shift: a van he has a charge for, a gate.
                continue;
            }

            State.PropGone[i] = true;
            if (prop.Breaks > 0)
            {
                // A crate caught in a blast is matchwood: it adds nothing of its own.
            }
            else if (prop.Glass)
            {
                Events.Add(new SimEvent(SimEventKind.GlassBroken, i, middle));
            }
            else
            {
                _chain.Add((new Blast(middle, Level.Props[i].Room, DrumRadius, DrumDamage) { ByGuard = blast.ByGuard, By = Harm.Drum }, ChainSeconds));
            }
        }

        SetOffTripBombs(blast);
        for (int i = 0; i < Level.Def.Devices.Count; i++)
        {
            if (Devices.BlastBreaks(Level.Def.Devices[i].Kind) && (blast.Planted || !Level.Def.Devices[i].ChargeOnly) && ReachesThing(blast, Level.Def.Devices[i].Position))
            {
                Devices.OnBlast(i, Events, Messages);
            }
        }

        Figures.Doing = before;
    }

    /// <summary>
    /// Whether a blast reaches something fixed in the level: a device, a pane, a fuel drum. Walls, floors and
    /// shut doors stop it. Props do not: a crate in the way doesn't save the generator behind it, and the
    /// thing may itself be a prop, or be bolted to one.
    /// </summary>
    private bool ReachesThing(in Blast blast, Vector3 point)
    {
        Vector3 to = point - blast.Position;
        float distance = to.Length();
        if (distance > blast.Radius)
        {
            return false;
        }

        if (distance < BlastPointBlank)
        {
            return true;
        }

        Vector3 direction = to / distance;
        if (IntoItsOwnWall(blast, direction, distance))
        {
            return false;
        }

        Vector3 from = blast.Position + direction * BlastStandOff;
        float left = distance - BlastStandOff - BlastStopsShort;
        int room = Level.FindRoom(from, blast.Room);
        for (int pass = 0; pass < MostPropsInTheWay && left > 0f; pass++)
        {
            if (!Level.RayCast(State, from, direction, left, room, out RayHit hit))
            {
                return true;
            }

            if (hit.Kind != RayHitKind.Prop)
            {
                return false;
            }

            // Carry on from just inside the prop: a ray that starts inside a box doesn't see it.
            float step = hit.Distance + InsideProp;
            from += direction * step;
            left -= step;
            room = hit.Room;
        }

        return true;
    }

    /// <summary>Nearer than this to a blast, in metres, nothing can be in the way.</summary>
    private const float BlastPointBlank = 0.4f;

    /// <summary>How far out from its centre a blast's rays start, in metres: clear of whatever the charge is stuck to.</summary>
    private const float BlastStandOff = 0.2f;

    /// <summary>How far short of the point a blast's ray stops, in metres: the point is on a surface, not behind it.</summary>
    private const float BlastStopsShort = 0.1f;

    /// <summary>How far past a prop's face the ray is picked up again, in metres, and the most props it will pass.</summary>
    private const float InsideProp = 0.02f;

    /// <inheritdoc cref="InsideProp"/>
    private const int MostPropsInTheWay = 6;

    /// <summary>
    /// Whether a blast reaches a point, and how much of it: all of it at the centre, none at the radius, and
    /// nothing at all through a wall, a shut door or a prop.
    /// </summary>
    private bool Felt(in Blast blast, Vector3 point, out float share)
    {
        share = 0f;
        Vector3 to = point - blast.Position;
        float distance = to.Length();
        if (distance >= blast.Radius)
        {
            return false;
        }

        share = 1f - distance / blast.Radius;
        if (distance < BlastPointBlank)
        {
            return true;
        }

        // From a little way out of whatever the charge is stuck to, towards the point.
        Vector3 direction = to / distance;
        if (IntoItsOwnWall(blast, direction, distance))
        {
            return false;
        }

        Vector3 from = blast.Position + direction * BlastStandOff;
        return !Level.RayCast(State, from, direction, distance - BlastStandOff - BlastStopsShort, Level.FindRoom(from, blast.Room), out _);
    }

    /// <summary>
    /// Whether a blast's ray starts by going into the wall, floor or shut door the charge is fixed to.
    /// The stand-off that clears a charge of the thing it is stuck to also carried the ray through a
    /// wall four centimetres behind it: a charge by a landing door killed a man in the flat with the
    /// door shut, and took 45 off the caretaker through two walls (second hostile review of SAFEHOUSE).
    /// A prop is not a wall: a charge on a generator still reaches what is beyond it.
    /// </summary>
    private bool IntoItsOwnWall(in Blast blast, Vector3 direction, float distance) =>
        Level.RayCast(State, blast.Position, direction, MathF.Min(distance, BlastStandOff + 0.05f), blast.Room, out RayHit near)
        && near.Kind != RayHitKind.Prop;
}
