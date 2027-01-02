using System.Numerics;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What the player's weapons do to the world: shots (one round or a shotgun's nine, through glass and thin
// doors, bent a little by auto-aim), and blows with a gun or the knife.
public sealed partial class GameSim
{
    /// <summary>How much of its damage a round keeps after going through a pane of glass, and through a thin door.</summary>
    public const float GlassKeeps = 0.75f;

    /// <inheritdoc cref="GlassKeeps"/>
    public const float ThinDoorKeeps = 0.5f;

    /// <summary>How far past a surface a round that goes through it is picked up again, in metres.</summary>
    private const float PassMetres = 0.2f;

    /// <summary>The most surfaces one round goes through.</summary>
    private const int MostPasses = 2;

    /// <summary>How far a strike with a gun reaches, in metres across the floor. A first guess.</summary>
    public const float MeleeReach = 1.5f;

    /// <summary>How far a slash with the knife reaches: you have to be closer than with a gun butt.</summary>
    public const float KnifeReach = 1.25f;

    /// <summary>How far off the view's centre line someone can be and still be struck, as a cosine (about 40°).</summary>
    public const float MeleeConeCosine = 0.77f;

    /// <summary>The widest auto-aim reaches off the centre of the view, in degrees, at full strength.</summary>
    public const float AutoAimDegrees = 7f;

    /// <summary>How far away auto-aim will pick someone out, in metres.</summary>
    public const float AutoAimMetres = 45f;

    // One shot's hits on figures, gathered so a man caught by six pellets reacts once, to all of them.
    private readonly (int Figure, FigureHit Result, BodyHit Body, Vector3 Direction, float Damage)[] _shotHits =
        new (int, FigureHit, BodyHit, Vector3, float)[16];

    private int _shotHitCount;
    private bool _dartHit;

    /// <summary>
    /// How strongly shots from the hip are pulled onto someone near the centre of the view: 0 off, 1 full.
    /// The host sets it from the device in use: on for a gamepad, off for the mouse (BRIEF §10).
    /// </summary>
    public float AutoAim { get; set; }

    /// <summary>
    /// Where a shot from the hip really goes: straight down the view, unless auto-aim is on and someone
    /// standing is near enough to the centre of it and in plain sight, in which case at their chest.
    /// Precision aim is never helped: the crosshair is yours.
    /// </summary>
    public Vector3 AutoAimed(Vector3 eye, Vector3 aim, int eyeRoom)
    {
        if (AutoAim <= 0f || Aim.Aiming)
        {
            return aim;
        }

        float best = MathF.Cos(AutoAimDegrees * AutoAim * MathF.PI / 180f);
        Vector3 chosen = aim;
        for (int i = 0; i < Figures.States.Count; i++)
        {
            // Help with the aim never pulls onto a civilian or a hostage (BRIEF §9). The bullets still can.
            FigureState figure = Figures.States[i];
            if (figure.IsDown || People.PersonOf(i) is not null)
            {
                continue;
            }

            Vector3 chest = Figures.StrikePoint(i);
            Vector3 to = chest - eye;
            float distance = to.Length();
            if (distance < 0.5f || distance > AutoAimMetres)
            {
                continue;
            }

            float cosine = Vector3.Dot(to / distance, aim);
            if (cosine > best && Level.HasClearSight(State, eye, chest, eyeRoom))
            {
                best = cosine;
                chosen = to / distance;
            }
        }

        // A drone gun that is out and not a friend is helped onto as a man is.
        for (int i = 0; i < DroneGuns.Count; i++)
        {
            Vector3 to = DroneGunAt(i) - eye;
            float distance = to.Length();
            if (DroneGuns[i] is { Friend: false, Stage: not (DroneGunStage.Hidden or DroneGunStage.Broken) } && distance is > 0.5f and < AutoAimMetres
                && Vector3.Dot(to / distance, aim) > best && Level.HasClearSight(State, eye, DroneGunAt(i), eyeRoom))
            {
                best = Vector3.Dot(to / distance, aim);
                chosen = to / distance;
            }
        }

        return chosen;
    }

    /// <summary>
    /// Traces the shot just fired: from the eye, through the crosshair, off by the gun's spread. The nearest
    /// thing wins, whether wall, prop, door or body part (BRIEF §2). A shotgun does this nine times. Reports
    /// the shot, what it struck, and its flash.
    /// </summary>
    private void FireShot()
    {
        WeaponDefinition gun = Weapons.Current!.Definition;
        _shotProps.Clear();
        Vector3 eye = ViewEye;
        int eyeRoom = Level.FindRoom(eye, Player.Room);
        bool moving = new Vector2(Player.Velocity.X, Player.Velocity.Z).Length() > SpeedCountsAsMoving || !Player.Grounded;

        Guards.UnplacedBeyond = Weapons.LastShotNoiseMetres <= QuietShotNoiseMetres ? _quietShotMetres : 0f;

        // Spread: tilt the aim by a random point in a disc whose radius is the tangent of the spread angle.
        // The bloom is what there was before this shot: its own belongs to the next one.
        Vector3 aim = AutoAimed(eye, Aim.Direction(Player.Yaw, Player.Pitch), eyeRoom);
        float degrees = Weapons.ShotSpreadDegrees(moving, Aim.Aiming);
        float spread = MathF.Tan(degrees * MathF.PI / 180f);
        Vector3 right = Vector3.Normalize(Vector3.Cross(aim, Vector3.UnitY));
        Vector3 up = Vector3.Cross(right, aim);

        // Guards hear it by the same routes the player's ears use. A burst is one noise, not ten.
        if (_shotNoiseIn <= 0f)
        {
            _shotNoiseIn = NoiseEverySeconds;

            // Under a roll of thunder a shot is lost in it (SHIPYARD).
            float heard = ShotNoiseNow(Weapons.LastShotNoiseMetres);
            if (heard > 0f)
            {
                Guards.OnNoise(eye, eyeRoom, heard, gunshot: true);
                Devices.OnNoise(eye, eyeRoom, heard);
                People.OnGunshot(eye);
                NoteShotHeard(eye, heard);
            }
        }

        if (gun.FlashRadius > 0f)
        {
            Flash(eye + aim * 0.6f, gun.FlashRadius);
        }

        if (gun.Rocket)
        {
            Events.Add(new SimEvent(SimEventKind.ShotFired, -1, eye, Weapons.LastShotNoiseMetres, aim, Weapons.CurrentIndex));
            Mission.Stats.NoteShot(false);
            _shotHitCount = 0;
            NoteLastShot(gun, struck: false);
            LaunchRocket(gun, aim);
            return;
        }

        _shotHitCount = 0;
        Harm before = Blame(new Harm(HarmKind.Gun, gun.Id));
        int pellets = Math.Max(1, gun.Pellets);
        for (int pellet = 0; pellet < pellets; pellet++)
        {
            Vector2 off = _random.NextInDisc() * spread;
            Vector3 direction = Vector3.Normalize(aim + right * off.X + up * off.Y);
            if (pellet == 0)
            {
                // One report for the whole shot: the view kicks once and the sound plays once.
                Events.Add(new SimEvent(SimEventKind.ShotFired, -1, eye, Weapons.LastShotNoiseMetres, pellets > 1 ? aim : direction, Weapons.CurrentIndex));
            }

            float flew = TraceRound(eye, direction, eyeRoom, gun);
            if (pellet == 0)
            {
                Events.Add(new SimEvent(SimEventKind.Tracer, -1, eye, flew, direction, Detail: 0));
            }
        }

        // Everyone hit reacts once, to the whole of what hit them: nine pellets are one heavy blow.
        Mission.Stats.NoteShot(_shotHitCount > 0 || _boardHit);
        NoteLastShot(gun, struck: _shotHitCount > 0 || _boardHit || _dartHit);
        _boardHit = _dartHit = false;
        Figures.Doing = before;
        for (int i = 0; i < _shotHitCount; i++)
        {
            (int figure, FigureHit result, BodyHit body, Vector3 direction, float damage) = _shotHits[i];
            Mission.Stats.NoteHit(result.Zone);
            Guards.OnShot(figure, result, body.Part, body.LocalPoint, direction, eye, damage, Events);
        }
    }

    /// <summary>A shot heard no further than this, in metres, is a silenced one.</summary>
    private const float QuietShotNoiseMetres = 12f;

    private readonly float _quietShotMetres;

    /// <summary>
    /// One round's flight. It stops at the first body or solid thing, except that a pane of glass (which it
    /// breaks) and a thin wooden door let it through, weaker. Returns how far it flew, in metres: the gun's
    /// whole range if nothing stopped it.
    /// </summary>
    private float TraceRound(Vector3 origin, Vector3 direction, int room, WeaponDefinition gun)
    {
        float keeps = 1f, travelled = 0f;
        for (int pass = 0; pass <= MostPasses && room >= 0; pass++)
        {
            bool hitWorld = Level.RayCast(State, origin, direction, ShotRange - travelled, room, out RayHit worldHit);
            float reach = hitWorld ? worldHit.Distance : ShotRange - travelled;

            // The player's rounds go by whoever is fighting beside them: a partner is never in the way.
            bool struck = Figures.RayCast(origin, direction, reach, Seconds, out int figure, out BodyHit bodyHit, except: PartnerFigure);

            // Clear of every wall as far as him, and yet no line of sight: the round went out of the
            // rooms on the way. Where the level says so, it is gone.
            if (struck && Level.Def.RoundsLeave && !Level.HasLineOfSight(State, origin, origin + direction * MathF.Max(0f, bodyHit.Distance - 0.4f), room))
            {
                struck = false;
            }

            float craft = struck ? bodyHit.Distance : reach;
            if (StrikeHelicopter(origin, direction, gun.DamageAt(travelled + craft) * keeps, ref craft))
            {
                return travelled + craft;
            }

            float sled = struck ? bodyHit.Distance : reach;
            if (StrikeSled(origin, direction, gun.DamageAt(travelled + sled) * keeps, ref sled))
            {
                return travelled + sled;
            }

            float board = struck ? bodyHit.Distance : reach;
            if (_boardProps.Length > 0 && StrikeBoard(origin, direction, ref board))
            {
                return travelled + board;
            }

            float drone = struck ? bodyHit.Distance : reach;
            if (StrikeDroneGun(origin, direction, gun, travelled, keeps, ref drone))
            {
                _boardHit = true;
                return travelled + drone;
            }

            if (struck && Guards.IsTwin(Guards.GuardOf(figure)))
            {
                // One of Haoran's twins: out of the way of it, or her blade is in the way, or it finds her (Guards.Twins.cs).
                Vector3 met = origin + direction * bodyHit.Distance;
                float torso = gun.SleepSeconds > 0f ? 0f : gun.DamageAt(travelled + bodyHit.Distance) * keeps;
                TwinHit came = Guards.TwinTakes(Guards.GuardOf(figure), torso, bodyHit.Part, Events);
                if (came == TwinHit.Turned)
                {
                    Events.Add(new SimEvent(SimEventKind.RoundTurned, figure, met, Direction: -direction));
                    return travelled + bodyHit.Distance;
                }

                struck = came == TwinHit.Struck;
            }

            if (struck)
            {
                Vector3 point = origin + direction * bodyHit.Distance;
                if (gun.SleepSeconds > 0f)
                {
                    DartStrikes(figure, bodyHit, gun);
                    _dartHit = true;
                    Events.Add(new SimEvent(SimEventKind.BulletHit, figure, point, travelled + bodyHit.Distance, -direction, (int)SurfaceKind.Flesh));
                    return travelled + bodyHit.Distance;
                }

                float roundDamage = gun.DamageAt(travelled + bodyHit.Distance) * keeps;
                bool staggers = HitZones.ZoneOf(bodyHit.Part) == HitZone.Head && !Figures.HelmetCovers(figure, bodyHit) && Guards.HeadShotStaggers(figure, gun);
                FigureHit result = Figures.ApplyHit(figure, bodyHit, roundDamage, direction, point, Seconds, Events, headKills: gun.Pellets <= 1, headStaggers: staggers, pierces: gun.PiercesHelmets, byPlayer: true);
                Guards.OnRoundPassed(origin, point, figure);
                RoundNearNests(origin, point, figure);
                Devices.OnBulletPassed(origin, point, Events, Messages);
                NoteShotHit(figure, result, bodyHit, direction, roundDamage);
                LeaveRound(gun, new Vector3(point.X, Figures.States[figure].Position.Y + SpentRoundLift, point.Z), Figures.States[figure].Room);
                Events.Add(new SimEvent(SimEventKind.BulletHit, figure, point, travelled + bodyHit.Distance, -direction, (int)SurfaceKind.Flesh));
                return travelled + bodyHit.Distance;
            }

            RoundNearNests(origin, origin + direction * reach, struck: -1);
            Devices.OnBulletPassed(origin, origin + direction * reach, Events, Messages);
            if (!hitWorld)
            {
                return ShotRange;
            }

            // A shot that strikes a lamp's fitting puts it out; one on an alarm button breaks it.
            // Whoever it lands beside knows he is being shot at, unless it was a lamp it took: guards have
            // their own way of answering a light going out, and shooting out lights is how you hide.
            float through = PassesThrough(worldHit);
            if (NearestLitLamp(worldHit.Point, LampHitRadius) < 0)
            {
                Guards.OnRoundPassed(origin, worldHit.Point, struck: -1);
            }

            StrikeWorld(worldHit, from: origin);
            if (worldHit.Kind == RayHitKind.Prop)
            {
                _shotProps.Add(worldHit.Index);
            }

            if (worldHit.Kind == RayHitKind.Prop && IsTank(worldHit.Index))
            {
                BreakTank(worldHit.Index);
            }

            if (through <= 0f)
            {
                LeaveRound(gun, worldHit.Point + worldHit.Normal * SpentRoundLift, worldHit.Room);
                return travelled + worldHit.Distance;
            }

            keeps *= through;
            travelled += worldHit.Distance + PassMetres;
            origin = worldHit.Point + direction * PassMetres;
            room = Level.FindRoom(origin, worldHit.Room);
        }

        // Spent after as many surfaces as a round goes through, or out of the level beyond one.
        return travelled;
    }

    /// <summary>
    /// How much of a round gets through what it has just struck: most of it through glass, half through a
    /// wooden door, none through anything else.
    /// </summary>
    private float PassesThrough(in RayHit hit) => hit.Kind switch
    {
        RayHitKind.Prop when Level.Props[hit.Index].Def is { Glass: true, OneWay: false } && !State.PropGone[hit.Index] => GlassKeeps,
        RayHitKind.Door when Surfaces.FromTexture(Level.TextureAt(hit)) == SurfaceKind.Wood => ThinDoorKeeps,
        _ => 0f,
    };

    /// <summary>Adds a hit to what this shot has done to a figure, so several pellets count as one blow.</summary>
    private void NoteShotHit(int figure, in FigureHit result, in BodyHit body, Vector3 direction, float damage)
    {
        for (int i = 0; i < _shotHitCount; i++)
        {
            if (_shotHits[i].Figure == figure)
            {
                // Keep the pellet that put him down, if one did; the damage is the sum.
                FigureHit kept = _shotHits[i].Result.WentDown ? _shotHits[i].Result : result;
                BodyHit where = _shotHits[i].Result.WentDown ? _shotHits[i].Body : body;
                _shotHits[i] = (figure, kept, where, direction, _shotHits[i].Damage + damage);
                return;
            }
        }

        if (_shotHitCount < _shotHits.Length)
        {
            _shotHits[_shotHitCount++] = (figure, result, body, direction, damage);
        }
    }

    /// <summary>
    /// The moment a strike connects. With a gun: someone on their feet within reach and ahead, with nothing
    /// between, is knocked out if he didn't see it coming or has no gun, and only hurt if he did (D-81, D-722). With the knife: he
    /// is killed if he didn't see it coming, and cut if he did. Otherwise the blow lands on whatever is in
    /// front, or swings through air.
    /// </summary>
    private void LandStrike()
    {
        bool slash = Weapons.StrikeIsSlash;
        WeaponDefinition blade = Weapons.Current?.Definition ?? Arsenal.Knife;
        float reachMetres = !slash ? MeleeReach : blade.ReachMetres > 0f ? blade.ReachMetres : KnifeReach;
        Vector3 eye = Player.Eye;
        int eyeRoom = Level.FindRoom(eye, Player.Room);
        int figure = Figures.FindInReach(eye, Player.Yaw, reachMetres, MeleeConeCosine, except: PartnerFigure);
        if (figure >= 0)
        {
            Vector3 point = Figures.StrikePoint(figure);
            if (Level.HasLineOfSight(State, eye, point, eyeRoom))
            {
                if (slash)
                {
                    Harm before = Blame(new Harm(HarmKind.Slash, blade.Id));
                    Guards.OnSlashed(figure, Player.Position, Weapons.StrikeIsHeavy ? blade.HeavyDamage : blade.Damage, Seconds, Events);
                    Figures.Doing = before;
                }
                else
                {
                    Strike(figure, certain: false);
                }

                Events.Add(new SimEvent(SimEventKind.MeleeHit, figure, point, slash ? 1f : 0f, Detail: (int)SurfaceKind.Flesh));
                return;
            }
        }

        Vector3 forward = Spectator.Forward(Player.Yaw, Player.Pitch);
        if (Level.RayCast(State, eye, forward, reachMetres, eyeRoom, out RayHit hit))
        {
            SurfaceKind surface = Surfaces.FromTexture(Level.TextureAt(hit));
            Events.Add(new SimEvent(SimEventKind.MeleeHit, -1, hit.Point, slash ? 1f : 0f, hit.Normal, (int)surface));
        }
    }

    /// <summary>
    /// A blow or the stun device on somebody. Whoever the player has come for only goes to the floor for a moment:
    /// out cold they could never be brought away, and the mission could be neither won nor lost (hostile review, R44).
    /// </summary>
    private void Strike(int figure, bool certain)
    {
        if (People.PersonOf(figure) is Person person && person.Def.Role != FigureRole.Civilian)
        {
            People.Daze(figure, FlashBlindSeconds);
            NoteBlow(figure);
            return;
        }

        Harm before = Blame(new Harm(HarmKind.Blow));
        Guards.OnStruck(figure, Player.Position, Seconds, Events, certain);
        Figures.Doing = before;
    }
}
