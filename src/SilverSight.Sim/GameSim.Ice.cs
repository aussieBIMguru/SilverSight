using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A helicopter that comes down on ice (IceSiteDef; SURFACE, R56): it goes through, slides under tail last, and blows up at the bottom.
// Every number is a first guess until played.
public sealed partial class GameSim
{
    /// <summary>Seconds it takes to go under, and then until it goes up down there.</summary>
    public const float SinkSeconds = 4.2f, GeyserAfterSeconds = 1.5f;

    /// <summary>How far down it goes in that time, in metres.</summary>
    private const float SinkMetres = 7f;

    /// <summary>How far through it drops as it hits, in metres, and how many times a second it could do that.</summary>
    private const float SettlesMetres = 0.9f, SettlesQuickly = 4f;

    /// <summary>How far past the hole's edge its landing hurts, and the water it throws up, in metres; and how clear of the edge the player is put.</summary>
    private const float IceHurtsBeyond = 1f, GeyserHurtsBeyond = 2f, IceClearMetres = 0.3f;

    /// <summary>Ice nearer the player than this is left for another, in metres: nobody is to have one land on them unawares.</summary>
    public const float IceNearestMetres = 15f;

    /// <summary>What it does to whoever is where it lands, at the middle; and what the water it throws up does to anybody beside the hole.</summary>
    private const float IceDamage = 120f, GeyserDamage = 25f;

    /// <summary>How far its landing and the blast under the water are heard, in metres.</summary>
    private const float IceNoiseMetres = 120f;

    private readonly List<string> _iceBroken = [];

    /// <summary>Where a helicopter that has been hit comes down.</summary>
    public Vector3 HelicopterCrash(int index) => _heliCrew is null ? Level.Def.Helicopters[index].CrashAt : _heliCrew[index].CrashAt;

    /// <summary>Whether a helicopter came down on ice, and so leaves no wreck.</summary>
    public bool HelicopterSinks(int index) => _heliCrew?[index].Ice is not null;

    /// <summary>Whether a thing is part of a hole a helicopter makes. No blast shifts that: the water would go, and what keeps people out of it.</summary>
    private bool IsBrokenIce(string prop)
    {
        IReadOnlyList<HelicopterDef> helicopters = Level.Def.Helicopters;
        for (int h = 0; h < helicopters.Count; h++)
        {
            foreach (IceSiteDef site in helicopters[h].Ice)
            {
                if (prop.StartsWith(site.Broken, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void HideTheHoles(HelicopterDef def)
    {
        foreach (IceSiteDef site in def.Ice)
        {
            if (!_iceBroken.Contains(site.Broken))
            {
                ShowTheHole(site, there: false);
            }
        }
    }

    private void ShowTheHole(IceSiteDef site, bool there)
    {
        for (int p = 0; p < Level.Props.Count; p++)
        {
            if (Level.Props[p].Def.Id.StartsWith(site.Broken, StringComparison.Ordinal))
            {
                State.PropGone[p] = !there;
            }
        }
    }

    /// <summary>The nearest unbroken ice to a helicopter that is not on top of the player; failing that the furthest from them.</summary>
    private void ChooseTheIce(int index)
    {
        IceSiteDef[] sites = Level.Def.Helicopters[index].Ice;
        Vector3 at = HelicopterAt(index);
        IceSiteDef? best = null, furthest = null;
        float nearest = float.MaxValue, most = -1f;
        foreach (IceSiteDef site in sites)
        {
            if (_iceBroken.Contains(site.Broken))
            {
                continue;
            }

            float fromPlayer = Flat(site.At - Player.Position).Length(), away = Flat(site.At - at).Length();
            if (fromPlayer > most)
            {
                (furthest, most) = (site, fromPlayer);
            }

            if (fromPlayer >= IceNearestMetres && away < nearest)
            {
                (best, nearest) = (site, away);
            }
        }

        if ((best ?? furthest) is IceSiteDef chosen)
        {
            _iceBroken.Add(chosen.Broken);
            (_heliCrew![index].Ice, _heliCrew[index].CrashAt) = (chosen, chosen.At);
        }
    }

    private void GoThroughTheIce(int index, IceSiteDef ice)
    {
        _heliHitAt![index] = _heliShift![index];
        HurtAround(ice.At, ice.Metres + IceHurtsBeyond, IceDamage);
        ClearOut(ice);
        ShowTheHole(ice, there: true);
        Turn(index, HelicopterStage.Sinking);
        Events.Add(new SimEvent(SimEventKind.IceBroken, index, ice.At, ice.Metres));
        Guards.OnNoise(ice.At, Level.FindRoom(ice.At + Vector3.UnitY * 0.2f), IceNoiseMetres, gunshot: false);
    }

    private void StepSinking(int index)
    {
        HelicopterCrew crew = _heliCrew![index];
        float clock = _heliClock![index], under = MathF.Min(1f, clock / SinkSeconds);

        // It sits for a moment, half through, and then goes all at once.
        _heliShift![index] = _heliHitAt![index] - Vector3.UnitY * (SettlesMetres * MathF.Min(1f, clock * SettlesQuickly) + (SinkMetres - SettlesMetres) * under * under * under);
        if (under >= 1f && !State.PropGone[_heliBody![index]])
        {
            Show(_heliProps![index], false);
        }

        if (clock < SinkSeconds + GeyserAfterSeconds)
        {
            return;
        }

        Vector3 at = crew.CrashAt;
        Turn(index, HelicopterStage.Down);
        Events.Add(new SimEvent(SimEventKind.Geyser, index, at, crew.Ice!.Metres));
        HurtAround(at, crew.Ice.Metres + GeyserHurtsBeyond, GeyserDamage);
        Guards.OnNoise(at, Level.FindRoom(at + Vector3.UnitY * 0.2f), IceNoiseMetres, gunshot: false);
    }

    /// <summary>Hurts everybody within so many metres of a place on the ground, less the further off they are.</summary>
    private void HurtAround(Vector3 at, float metres, float damage)
    {
        float off = Flat(Player.Position - at).Length();
        if (off < metres && !PlayerDead)
        {
            Vector3 towards = at - Player.Position;
            HurtPlayer(damage * (1f - off / metres) * Difficulty.BlastToYou, towards.LengthSquared() > 1e-4f ? Vector3.Normalize(towards) : Vector3.UnitY, Player.Position + Vector3.UnitY, cause: DeathCauses.Blast);
        }

        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            float share = 1f - Flat(body.Position - at).Length() / metres;
            if (share > 0f && !body.IsDown && !body.Absent)
            {
                Mission.NoteGuardHit(i, Tick);
                bool died = Figures.Hurt(i, damage * share, Seconds, Events);
                Guards.OnBlast(i, at, died, Events);
            }
        }
    }

    /// <summary>Nobody is left standing where the ice has gone: the player is thrown clear of it, and a guard there is lost.</summary>
    private void ClearOut(IceSiteDef ice)
    {
        Vector3 off = (Player.Position - ice.At) with { Y = 0f };
        float clear = ice.Metres + Player.Tuning.Radius + IceClearMetres, metres = off.Length();
        if (metres < clear)
        {
            Vector3 way = metres > 0.1f ? off / metres : Vector3.UnitZ;
            Player.Nudge(Level, State, new Vector2(way.X, way.Z) * (clear - metres));
        }

        TakeWrecks(ice.At, ice.Metres + SledWreckMetres);

        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            if (!body.Absent && Flat(body.Position - ice.At).Length() < ice.Metres)
            {
                if (!body.IsDown)
                {
                    Mission.NoteGuardHit(i, Tick);
                    KillFigure(i);
                }

                body.Absent = true;
            }
        }
    }
}
