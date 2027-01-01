using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Fighters on the player's side (JUNGLE's commandos; AlliesDef). The sim brings them in, moves them up a
// line at a time as the player goes forward, and runs the fight between them and the guards: each side
// shoots at the nearest of the other it can see, every shot an ordinary ray that a wall, a crate or a
// body stops. An ally never fires with the player or anyone who is not a guard in his line. How they
// walk is People.Allies.cs; how a guard holds on one is Guards.Allies.cs.
public sealed partial class GameSim
{
    /// <summary>Steps between one fighter looking again for someone to shoot at. Staggered, so they do not all look at once.</summary>
    private const int AllyLookEverySteps = 10;

    /// <summary>How long a fighter keeps his gun on whoever he last picked, in seconds, without looking again.</summary>
    private const float AllyHoldSeconds = 0.5f;

    /// <summary>The heights above the feet a fighter looks from and aims at, in metres.</summary>
    private const float AllyEyeHeight = 1.55f, AllyChestHeight = 1.2f, AllyMuzzleHeight = 1.4f;

    private Person[]? _allies;
    private int[] _allyTarget = [], _guardTarget = [];
    private float[] _allyShotIn = [], _guardAllyShotIn = [];
    private Vector2[] _allyLineCentres = [];
    private int _allyLine, _allyWanted;
    private double _allyMoveAt;

    /// <summary>The line the allies are on or making for; −1 before they come in.</summary>
    public int AllyLine => People.AlliesIn ? _allyLine : -1;

    /// <summary>How many allies are on their feet.</summary>
    public int AlliesStanding
    {
        get
        {
            int standing = 0;
            for (int i = 0; _allies is not null && i < _allies.Length; i++)
            {
                standing += Figures.States[_allies[i].Figure].Solid ? 1 : 0;
            }

            return standing;
        }
    }

    private void StepAllies(float stepSeconds)
    {
        if (Level.Def.Mission?.Allies is not AlliesDef def)
        {
            return;
        }

        _allies ??= SetUpAllies(def);
        if (!People.AlliesIn)
        {
            if (Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                return;
            }

            People.BringInAllies(def.Gun, def.Health, def.Helmets);
            _allyLine = 0;
            if (def.Call.Length > 0)
            {
                Messages.Add(def.Call);
            }
        }

        // A line is wanted once the player has gone on to it: come within a few paces of its middle.
        // They follow the push and do not lead it; they take the lines in order, one at a time, with
        // a pause on each, however far ahead the player has got.
        Vector2 player = new(Player.Position.X, Player.Position.Z);
        for (int line = _allyLineCentres.Length - 1; line > _allyWanted; line--)
        {
            if (Vector2.Distance(player, _allyLineCentres[line]) < def.AdvanceMetres)
            {
                _allyWanted = line;
                break;
            }
        }

        if (Level.Def.Mission.StormDoors is not null)
        {
            // Doors to be blown: they stand to them until then, and go in the moment they are down, whoever is with them.
            _allyWanted = DoorsStormed ? Math.Max(_allyWanted, Math.Min(1, _allyLineCentres.Length - 1)) : 0;
        }

        if (_allyLine < _allyWanted && Seconds >= _allyMoveAt)
        {
            _allyLine++;
            _allyMoveAt = Seconds + def.AdvanceSeconds;
        }

        for (int i = 0; i < _allies.Length; i++)
        {
            Person ally = _allies[i];
            FigureState body = Figures.States[ally.Figure];
            if (!body.Solid)
            {
                continue;
            }

            if (FinaleHolds)
            {
                // The last moment: every gun on the player, and nobody fires.
                People.AimAlly(ally, Player.Position, Seconds + 1.0);
                continue;
            }

            if (FinaleBegun && Level.Def.Mission?.Finale is { AlliesClose: true } finale)
            {
                // The fighting is over: they come up to the player, each from where he is, and stop a
                // couple of paces short. Sent again only when the player has moved, so that a man is
                // not made to plan his way afresh every step.
                Vector3 from = body.Position - Player.Position;
                from.Y = 0f;
                float away = from.Length();
                Vector3 stop = away > finale.StandOffMetres ? Player.Position + from / away * finale.StandOffMetres : body.Position;
                if (Vector3.DistanceSquared(stop, ally.AllyGoal) > 1f)
                {
                    People.SendAlly(ally, stop);
                }

                continue;
            }

            if (def.Lines.Length > 0 && def.Lines[_allyLine].Length > 0)
            {
                string[] line = def.Lines[_allyLine];
                if (Level.FindPad(line[i % line.Length]) is PadDef pad)
                {
                    People.SendAlly(ally, pad.Position);
                }
            }

            if (FinaleBegun)
            {
                continue;
            }

            if ((Tick + i) % AllyLookEverySteps == 0)
            {
                _allyTarget[i] = NearestGuardFor(body, def.RangeMetres);
            }

            int target = _allyTarget[i];
            _allyShotIn[i] -= stepSeconds;
            if (target < 0 || !Guards.CanFight(target))
            {
                _allyTarget[i] = -1;
                continue;
            }

            FigureState him = Guards.BodyOf(target);
            People.AimAlly(ally, him.Position, Seconds + AllyHoldSeconds);
            if (_allyShotIn[i] <= 0f)
            {
                _allyShotIn[i] = def.ShotSeconds * (0.75f + 0.5f * Roll(i, 1));
                AllyFires(ally.Figure, body, him, def, i);
            }
        }

        if (FinaleBegun)
        {
            return;
        }

        // The other way: a guard with no sight of the player and an ally in view turns on the ally.
        IReadOnlyList<GuardState> guards = Guards.All;
        for (int g = 0; g < guards.Count; g++)
        {
            _guardAllyShotIn[g] -= stepSeconds;
            if (!Guards.CanFight(g) || guards[g].SeesPlayer)
            {
                _guardTarget[g] = -1;
                continue;
            }

            FigureState body = Guards.BodyOf(g);
            if ((Tick + g) % AllyLookEverySteps == 0)
            {
                _guardTarget[g] = NearestAllyFor(body, def.RangeMetres);
            }

            int target = _guardTarget[g];
            if (target < 0 || !Figures.States[_allies[target].Figure].Solid)
            {
                _guardTarget[g] = -1;
                continue;
            }

            FigureState them = Figures.States[_allies[target].Figure];
            Guards.HoldOnAlly(g, them.Position, Seconds + AllyHoldSeconds);
            if (_guardAllyShotIn[g] <= 0f)
            {
                _guardAllyShotIn[g] = def.GuardShotSeconds * (0.75f + 0.5f * Roll(g, 2));
                Vector3 muzzle = Guards.MuzzleOf(g);
                Vector3 aim = ShotWay(muzzle, them.Position + Vector3.UnitY * AllyChestHeight, Roll(g, 3) < def.GuardHitChance, def.MissSpread, g + 50);
                bool rifle = guards[g].Def.Kind != GuardKind.Officer;
                Guards.Shots.Add(new GuardShot(g, muzzle, aim, 0f, Guards.GunOf(g)));
                Events.Add(new SimEvent(SimEventKind.GuardFired, guards[g].Figure, muzzle, 0f, aim, rifle ? 1 : 0));
            }
        }
    }

    /// <summary>One shot from an ally at a guard: held if anyone who is not a guard, or the player, is in its way.</summary>
    private void AllyFires(int shooter, FigureState body, FigureState him, AlliesDef def, int index, bool atTruce = false, float high = AllyChestHeight)
    {
        Vector3 forward = new(-MathF.Sin(body.Yaw), 0f, -MathF.Cos(body.Yaw));
        Vector3 muzzle = body.Position + Vector3.UnitY * AllyMuzzleHeight + forward * 0.45f;
        Vector3 chest = him.Position + Vector3.UnitY * high;
        float distance = Vector3.Distance(muzzle, chest);
        Vector3 aim = ShotWay(muzzle, chest, Roll(index, 4) < def.HitChance, def.MissSpread, index);
        int room = Level.FindRoom(muzzle, body.Room);
        bool hitWorld = Level.RayCast(State, muzzle, aim, GuardShotRange, room, out RayHit worldHit);
        float reach = hitWorld ? worldHit.Distance : GuardShotRange;
        bool hitFigure = Figures.RayCast(muzzle, aim, reach, Seconds, out int figure, out BodyHit bodyHit) && figure != shooter;

        // He holds his fire with the player in the lane, or anyone who is not one of the enemy. A partner, who is behind the
        // player for most of a mission, shoots past them: held back, they would hardly fire in any corridor.
        int struck = hitFigure ? Guards.GuardOf(figure) : -1;
        if ((!PlayerDead && shooter != PartnerFigure && RayHitsPlayer(muzzle, aim, distance + 6f, out _)) || (hitFigure && (struck < 0 || Guards.All[struck].Truce != atTruce)))
        {
            return;
        }

        Events.Add(new SimEvent(SimEventKind.GuardFired, -1, muzzle, 0f, aim, 1));
        Events.Add(new SimEvent(SimEventKind.Tracer, shooter, muzzle, hitFigure ? bodyHit.Distance : reach, aim, Detail: 1));
        if (!atTruce)
        {
            // One of theirs is no news to them.
            Guards.OnNoise(muzzle, room, AllyShotNoiseMetres, gunshot: true);
            AllyShots++;
        }

        if (hitFigure)
        {
            // His doing, not the player's: it is counted so, and the man struck does not go looking for the player.
            Vector3 point = muzzle + aim * bodyHit.Distance;
            float damage = GunById(def.Gun).DamageAt(bodyHit.Distance);
            Mission.NoteGuardHit(figure, Tick);
            FigureHit result = Figures.ApplyHit(figure, bodyHit, damage, aim, point, Seconds, Events);
            Guards.OnShot(figure, result, bodyHit.Part, bodyHit.LocalPoint, aim, muzzle, damage, Events, byGuard: true);
            Events.Add(new SimEvent(SimEventKind.BulletHit, figure, point, bodyHit.Distance, -aim, (int)SurfaceKind.Flesh));
        }
        else if (hitWorld)
        {
            StrikeWorld(worldHit, byGuard: true);
        }
    }

    /// <summary>How far an ally's shot is heard by guards, in metres. A first guess.</summary>
    public const float AllyShotNoiseMetres = 45f;

    /// <summary>Shots the allies have fired so far. For tests.</summary>
    public int AllyShots { get; private set; }

    /// <summary>The way a shot goes: straight at the point if aimed true, or thrown wide of it by a share of the distance.</summary>
    private Vector3 ShotWay(Vector3 from, Vector3 at, bool aimedTrue, float spread, int salt)
    {
        Vector3 to = at - from;
        if (!aimedTrue)
        {
            float distance = to.Length();
            float angle = Roll(salt, 5) * MathF.Tau;

            // Wide by at least the half of the spread: a miss that is a hit is not a miss.
            float off = distance * spread * (0.5f + 0.5f * Roll(salt, 6));
            to += new Vector3(MathF.Cos(angle) * off, MathF.Sin(angle) * off * 0.5f + off * 0.35f, MathF.Sin(angle) * off);
        }

        return to.LengthSquared() > 1e-8f ? Vector3.Normalize(to) : Vector3.UnitZ;
    }

    /// <summary>
    /// A number from 0 to 1 that depends only on the step and who is asking: the allies' own chance,
    /// so nothing they do shifts where the player's or the guards' shots land.
    /// </summary>
    private float Roll(int who, int what)
    {
        uint hash = (uint)Tick * 2654435761u ^ (uint)(who + 1) * 40503u ^ (uint)what * 2246822519u;
        hash ^= hash >> 15;
        hash *= 2246822519u;
        hash ^= hash >> 13;
        return (hash & 0xFFFFFF) / 16777216f;
    }

    /// <summary>The nearest guard an ally can see and reach, or −1.</summary>
    private int NearestGuardFor(FigureState body, float range)
    {
        int nearest = -1;
        float best = range * range;
        Vector3 eye = body.Position + Vector3.UnitY * AllyEyeHeight;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (!Guards.CanFight(g))
            {
                continue;
            }

            Vector3 chest = Guards.BodyOf(g).Position + Vector3.UnitY * AllyChestHeight;
            float distance = Vector3.DistanceSquared(eye, chest);
            if (distance < best && Level.HasClearSight(State, eye, chest, body.Room))
            {
                best = distance;
                nearest = g;
            }
        }

        return nearest;
    }

    /// <summary>The nearest ally a guard can see and reach, as an index into the allies, or −1.</summary>
    private int NearestAllyFor(FigureState guard, float range)
    {
        int nearest = -1;
        float best = range * range;
        Vector3 eye = guard.Position + Vector3.UnitY * Guards.Tuning.EyeHeight;
        for (int i = 0; _allies is not null && i < _allies.Length; i++)
        {
            FigureState body = Figures.States[_allies[i].Figure];
            if (!body.Solid)
            {
                continue;
            }

            Vector3 chest = body.Position + Vector3.UnitY * AllyChestHeight;
            float distance = Vector3.DistanceSquared(eye, chest);
            if (distance < best && Level.HasClearSight(State, eye, chest, guard.Room))
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }

    private Person[] SetUpAllies(AlliesDef def)
    {
        List<Person> found = [];
        foreach (Person person in People.All)
        {
            if (person.Def.Role == FigureRole.Ally && Array.IndexOf(def.Who, person.Def.Id) >= 0)
            {
                found.Add(person);
            }
        }

        _allyTarget = new int[found.Count];
        _allyShotIn = new float[found.Count];
        Array.Fill(_allyTarget, -1);
        _guardTarget = new int[Guards.All.Count];
        _guardAllyShotIn = new float[Guards.All.Count];
        Array.Fill(_guardTarget, -1);

        // The middle of each line, for judging how far the player has gone on.
        _allyLineCentres = new Vector2[def.Lines.Length];
        for (int line = 0; line < def.Lines.Length; line++)
        {
            Vector2 sum = Vector2.Zero;
            int count = 0;
            foreach (string id in def.Lines[line])
            {
                if (Level.FindPad(id) is PadDef pad)
                {
                    sum += new Vector2(pad.Position.X, pad.Position.Z);
                    count++;
                }
            }

            _allyLineCentres[line] = count > 0 ? sum / count : Vector2.Zero;
        }

        return [.. found];
    }
}
