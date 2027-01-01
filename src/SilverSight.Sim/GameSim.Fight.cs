using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The player's side of a fight (R6): leaning out of cover, being shot, and dying.
public sealed partial class GameSim
{
    /// <summary>How far a guard's shot is traced, in metres.</summary>
    public const float GuardShotRange = 200f;

    /// <summary>How far short of a wall a lean stops, in metres, so the eye never sits in it.</summary>
    private const float LeanClearance = 0.2f;

    /// <summary>Radius of the player's head for a bullet, in metres: what shows when they lean out.</summary>
    private const float HeadRadius = 0.13f;

    /// <summary>The player's body for a bullet, as a share of the radius they walk with: a little slimmer.</summary>
    private const float HitShareOfRadius = 0.92f;

    /// <summary>
    /// Leaning: while aiming, the lean buttons move the eye out sideways, as far as there is room. Only the
    /// head goes: guards see and shoot at what is really round the corner.
    /// </summary>
    private void StepLean(in PlayerCommand input, float stepSeconds)
    {
        float want = Aim.Aiming && !PlayerDead
            ? (input.IsHeld(CommandButtons.LeanRight) ? 1f : 0f) - (input.IsHeld(CommandButtons.LeanLeft) ? 1f : 0f)
            : 0f;
        float change = LeanPerSecond * stepSeconds;
        Lean = Lean < want ? MathF.Min(want, Lean + change) : MathF.Max(want, Lean - change);
        if (MathF.Abs(Lean) < 1e-4f)
        {
            Lean = 0f;
            LeanOffset = Vector3.Zero;
            return;
        }

        Vector3 towards = Spectator.Right(Player.Yaw) * MathF.Sign(Lean);
        float reach = MathF.Abs(Lean) * LeanMetres;
        if (Level.RayCast(State, Player.Eye, towards, reach + LeanClearance, Level.FindRoom(Player.Eye, Player.Room), out RayHit wall))
        {
            reach = MathF.Max(0f, wall.Distance - LeanClearance);
        }

        LeanOffset = towards * reach;
    }

    /// <summary>
    /// Traces every shot the guards fired this step. Each is an ordinary ray: the nearest of a wall, a prop,
    /// a door, another guard or the player stops it. So a crate saves you, a miss can break a lamp, and a
    /// man who steps into his friend's line of fire gets hit.
    /// </summary>
    private void ResolveGuardShots()
    {
        for (int i = 0; i < Guards.Shots.Count; i++)
        {
            GuardShot shot = Guards.Shots[i];
            int shooter = Guards.All[shot.Guard].Figure;
            People.OnGunshot(shot.Origin);
            int room = Level.FindRoom(shot.Origin, Figures.States[shooter].Room);
            bool hitWorld = Level.RayCast(State, shot.Origin, shot.Direction, GuardShotRange, room, out RayHit worldHit);
            float reach = hitWorld ? worldHit.Distance : GuardShotRange;

            bool hitFigure = Figures.RayCast(shot.Origin, shot.Direction, reach, Seconds, out int figure, out BodyHit bodyHit) && figure != shooter && !Guards.FiredPast(figure);
            if (hitFigure)
            {
                reach = bodyHit.Distance;
            }

            float at = 0f;
            bool hitPlayer = !PlayerDead && !shot.Wide && RayHitsPlayer(shot.Origin, shot.Direction, reach, out at);

            // Its streak ends where the round did: on the player, on whoever stepped into it, or on the wall.
            float flew = hitPlayer ? at : hitFigure || hitWorld ? reach : GuardShotRange;
            Events.Add(new SimEvent(SimEventKind.Tracer, shooter, shot.Origin, flew, shot.Direction, Detail: 1));
            if (hitPlayer)
            {
                HurtPlayer(shot.Damage, -shot.Direction, shot.Origin + shot.Direction * at);
                continue;
            }

            if (hitFigure && (StandoffSpares(figure) || CourseSpares(figure) || JailbreakSpares(figure)))
            {
                continue;
            }

            if (hitFigure && (SnatchSpares(figure) || PartnerSpares(figure)))
            {
                // The one they came to take: a round of theirs that finds him is no accident they are let have.
                continue;
            }

            if (hitFigure)
            {
                // An accident, and it counts: the round does to him what it would do to anyone.
                Vector3 point = shot.Origin + shot.Direction * bodyHit.Distance;
                float roundDamage = GunById(shot.GunId).DamageAt(bodyHit.Distance);
                Mission.NoteGuardHit(figure, Tick);
                FigureHit result = Figures.ApplyHit(figure, bodyHit, roundDamage, shot.Direction, point, Seconds, Events);
                Guards.OnShot(figure, result, bodyHit.Part, bodyHit.LocalPoint, shot.Direction, shot.Origin, roundDamage, Events, byGuard: true, ownSide: true);
                Events.Add(new SimEvent(SimEventKind.BulletHit, figure, point, bodyHit.Distance, -shot.Direction, (int)SurfaceKind.Flesh));
                continue;
            }

            if (hitWorld)
            {
                StrikeWorld(worldHit, byGuard: true, shot.Origin);
            }
        }

        Guards.Shots.Clear();
    }

    /// <summary>A bullet lands on the world: a mark and a sound, and a lamp or an alarm button it hits is broken.</summary>
    /// <param name="hit">What it struck.</param>
    /// <param name="byGuard">True when it was not the player's round: whatever that sets off is not the player's doing either (a tank, FORTRESS).</param>
    /// <param name="from">Where it was fired from, if known: a round into a pool splashes where it went in, not over what it would have struck below.</param>
    private void StrikeWorld(in RayHit hit, bool byGuard = false, Vector3? from = null)
    {
        string texture = Level.TextureAt(hit);
        SurfaceKind surface = Surfaces.IsWater(texture) ? SurfaceKind.Water : Surfaces.FromTexture(texture);
        Vector3 struck = hit.Point;
        if (Level.Def.Tide is TideDef tide && tide.Covers(struck.X, struck.Z) && struck.Y < TideY)
        {
            // The ground is under the tide: what is seen and heard is the round going into the water over it.
            (struck.Y, texture, surface) = (TideY, Surfaces.TideTexture, SurfaceKind.Water);
        }

        if (from is Vector3 origin && hit.Room >= 0 && Level.Rooms[hit.Room].Def.WaterY is float over && struck.Y < over && origin.Y > over)
        {
            struck = Vector3.Lerp(origin, struck, (origin.Y - over) / (origin.Y - struck.Y));
            (texture, surface) = (Surfaces.TideTexture, SurfaceKind.Water);
        }

        int door = hit.Kind == RayHitKind.Door ? hit.Index : -1;
        int prop = hit.Kind == RayHitKind.Prop ? hit.Index : hit.Kind == RayHitKind.Train ? SimEvent.OnTheMove : -1;
        Events.Add(new SimEvent(SimEventKind.BulletHit, -1, struck, hit.Distance, hit.Normal, (int)surface, door, prop, texture));

        int lamp = NearestLitLamp(hit.Point, LampHitRadius);
        if (lamp >= 0)
        {
            BreakLamp(lamp);
        }

        // An alarm button sparks at the first two bullets and blows up at the third: a small blast, enough
        // to hurt whoever has a hand on it, and nothing like as loud as a grenade.
        if (Guards.HitAlarmButtonNear(hit.Point, Events, out Vector3 button, out bool destroyed))
        {
            Vector3 off = button + hit.Normal * 0.12f;
            if (destroyed)
            {
                Explode(new Blast(off, hit.Room, AlarmBlastRadius, AlarmBlastDamage) { ByGuard = byGuard }, AlarmBlastNoiseMetres);
            }
            else
            {
                Flash(off, AlarmSparkRadius);
            }
        }

        Devices.OnBulletHit(hit.Point, Events, Messages);

        // Fuel that takes the place with it is the player's to set off and nobody else's (FuelDef).
        if (hit.Kind == RayHitKind.Prop && IsFuel(hit.Index))
        {
            StrikeFuel(hit.Index, byPlayer: !byGuard);
            return;
        }

        // A bullet in a fuel drum sets it off.
        if (hit.Kind == RayHitKind.Prop && Level.Props[hit.Index].Def.Explosive && !State.PropGone[hit.Index])
        {
            PropDef drum = Level.Props[hit.Index].Def;
            State.PropGone[hit.Index] = true;
            Explode(new Blast((drum.Min + drum.Max) / 2f, Level.Props[hit.Index].Room, DrumRadius, DrumDamage) { ByGuard = byGuard, By = Achievements.Harm.Drum });
        }

        // A wooden crate takes a few bullets and then bursts: a small bang, and no more cover (Gavin, 23
        // Dec 2026: "boxes should ideally blow up after 3 shots or so unless they're hard boxes").
        if (hit.Kind == RayHitKind.Prop && Level.Props[hit.Index].Def.Breaks > 0 && !State.PropGone[hit.Index]
            && ++State.PropHits[hit.Index] >= Level.Props[hit.Index].Def.Breaks)
        {
            PropDef crate = Level.Props[hit.Index].Def;
            State.PropGone[hit.Index] = true;
            Explode(new Blast((crate.Min + crate.Max) / 2f, Level.Props[hit.Index].Room, CrateRadius, CrateDamage) { ByGuard = byGuard }, CrateNoiseMetres);
        }

        // A pane of glass stops the first bullet and is gone: nothing to stop the next, or a body.
        if (hit.Kind == RayHitKind.Prop && Level.Props[hit.Index].Def is { Glass: true, OneWay: false })
        {
            State.PropGone[hit.Index] = true;
            Events.Add(new SimEvent(SimEventKind.GlassBroken, hit.Index, hit.Point, Direction: hit.Normal));
            Guards.AddTrace(hit.Point, hit.Room, loud: true);
        }
    }

    /// <summary>What killed the player, for the form (<see cref="DeathCauses"/>); empty while they live.</summary>
    public string CauseOfDeath { get; private set; } = string.Empty;

    /// <summary>The player is hit. Armour first, then health; at nothing, they are down.</summary>
    /// <param name="damage">How much.</param>
    /// <param name="towardsHarm">Unit direction from the player to what hurt them.</param>
    /// <param name="point">Where it struck.</param>
    /// <param name="wound">False for harm that isn't a bullet or a blast (a test bay's Hurt button): no mark, no thud.</param>
    /// <param name="cause">What to call it if it kills (<see cref="DeathCauses"/>).</param>
    private void HurtPlayer(float damage, Vector3 towardsHarm, Vector3 point, bool wound = true, string cause = DeathCauses.Gunfire)
    {
        if (LosingThePlace && cause != _placeCause)
        {
            // The plane, or the fuel, is what kills them, and only once it has all gone up.
            return;
        }

        if (Jumping || CourseClosing || Riding || (InJet && JetStage != JetStage.Ditched) || RopingIn || Stowed || Captive || RampSpares || LastWordsBeingSaid)
        {
            // It is won or lost, and only the last word is still being said (TRIAL, the ride out of ESCAPE, HAVEN's first count), or
            // the player has no hands to do anything about it.
            // Over the edge is away: a man shooting down from the parapet must not take that back.
            return;
        }

        bool wasUp = !PlayerDead;
        LastHurtBy = cause;
        Vitals.Hurt(damage, towardsHarm, Player.Position, Events);

        // Any hit throws you out of a terminal or away from a safe.
        Devices.LeaveScreen();
        if (wound)
        {
            Events.Add(new SimEvent(SimEventKind.BulletHit, -1, point, 0f, towardsHarm, (int)SurfaceKind.Flesh));

            // A small knock away from it, so a hit is felt as well as seen.
            Vector2 away = new(-towardsHarm.X, -towardsHarm.Z);
            if (wasUp && away.LengthSquared() > 1e-6f)
            {
                Player.Shove(Vector2.Normalize(away) * Player.Tuning.HitShoveSpeed);
            }
        }

        if (wasUp && PlayerDead)
        {
            CauseOfDeath = cause;
            Events.Add(new SimEvent(SimEventKind.PlayerDied, -1, Player.Position, Direction: towardsHarm));
            Messages.Add("YOU ARE DOWN");
        }
    }

    /// <summary>
    /// Whether a ray strikes the player within a distance: an upright cylinder from feet to the top of the
    /// head, plus the head itself where it really is, which is all that shows when leaning out.
    /// </summary>
    private bool RayHitsPlayer(Vector3 origin, Vector3 direction, float within, out float at)
    {
        at = float.MaxValue;
        if (Submerged)
        {
            // A round goes no distance in water (R64).
            return false;
        }

        float radius = Player.Tuning.Radius * HitShareOfRadius;
        float bottom = Player.Position.Y, top = Player.Position.Y + Player.Height;

        // The cylinder's side, in plan.
        Vector2 o = new(origin.X - Player.Position.X, origin.Z - Player.Position.Z), d = new(direction.X, direction.Z);
        float a = Vector2.Dot(d, d), b = 2f * Vector2.Dot(o, d), c = Vector2.Dot(o, o) - radius * radius;
        float disc = b * b - 4f * a * c;
        if (c < 0f && origin.Y >= bottom && origin.Y <= top)
        {
            // Fired from inside it: a muzzle pressed against the player. It can't miss.
            at = 0f;
        }
        else if (a > 1e-8f && disc >= 0f)
        {
            float t = (-b - MathF.Sqrt(disc)) / (2f * a);
            float y = origin.Y + direction.Y * t;
            if (t >= 0f && y >= bottom && y <= top)
            {
                at = t;
            }
        }

        // Its top, for a shot coming down from above.
        if (direction.Y < -1e-5f && origin.Y > top)
        {
            float t = (top - origin.Y) / direction.Y;
            Vector2 where = o + d * t;
            if (where.LengthSquared() <= radius * radius)
            {
                at = MathF.Min(at, t);
            }
        }

        // The head, where the eye is.
        Vector3 toHead = ViewEye - origin;
        float along = Vector3.Dot(toHead, direction);
        float missBy = (toHead - direction * along).LengthSquared();
        if (along > 0f && missBy <= HeadRadius * HeadRadius)
        {
            at = MathF.Min(at, along - MathF.Sqrt(HeadRadius * HeadRadius - missBy));
        }

        return at <= within;
    }

    /// <summary>A guard's gun by its id: any weapon in the arsenal, or the rifle if the id is unknown.</summary>
    private static WeaponDefinition GunById(string id) => Arsenal.Find(id) ?? Arsenal.KoltVarga74;
}
