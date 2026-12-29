using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Who is wanted this time (HuntDef; AIRPORT). The crowd stands where it always does; which of them it is, and which of the bags,
// is drawn from the sim's seed when the level starts, so a run can still be played again exactly.
public sealed partial class GameSim
{
    /// <summary>How near the player nobody comes in, in metres, and how far to the side of the view counts as looking that way, as a cosine.</summary>
    public const float ComesInMetres = 9f, ComesInCosine = 0.35f;

    /// <summary>Seconds after which the last of them comes in at the farthest place there is, whoever is looking.</summary>
    public const float ComesInLimitSeconds = 10f;

    private readonly SimRandom _pick;
    private double _lastDue = -1.0;

    /// <summary>The figure somebody wanted is this time, by their place in the mission's list; −1 while they are not in the level.</summary>
    public int WantedFigure(int wanted) => _wanted is not null && wanted >= 0 && wanted < _wanted.Length ? _wanted[wanted] : -1;

    /// <summary>The prop a marked bag is this time, by the mission's name for it; −1 if there is none.</summary>
    public int WantedBag(string id)
    {
        for (int i = 0; Hunt is HuntDef hunt && i < _bags.Length; i++)
        {
            if (_bagOf[i] >= 0 && hunt.Bags[_bagOf[i]].Id == id)
            {
                return _bags[i];
            }
        }

        return -1;
    }

    private int PickOf(int count) => Math.Min(count - 1, (int)(_pick.NextFloat() * count));

    private bool LastIsYetToCome(HuntDef hunt, int index) => hunt.LastComesLast && index == hunt.Wanted.Length - 1;

    /// <summary>Picks a figure for everybody wanted, no two in one room where it can be helped. The last may be kept out until later.</summary>
    private int[] PickWanted(HuntDef hunt)
    {
        int[] picked = new int[hunt.Wanted.Length];
        HashSet<int> rooms = [];
        for (int i = 0; i < picked.Length; i++)
        {
            int[] all = [.. hunt.Wanted[i].Candidates.Select(FigureIndex).Where(figure => figure >= 0)];
            if (LastIsYetToCome(hunt, i))
            {
                foreach (int figure in all)
                {
                    Figures.States[figure].Absent = true;
                    if (People.PersonOf(figure) is { } person)
                    {
                        person.Unafraid = true;
                    }
                }

                picked[i] = -1;
                continue;
            }

            int[] apart = [.. all.Where(figure => !rooms.Contains(Figures.States[figure].Room))];
            all = apart.Length > 0 ? apart : all;
            picked[i] = all.Length > 0 ? all[PickOf(all.Length)] : -1;
            if (picked[i] >= 0)
            {
                rooms.Add(Figures.States[picked[i]].Room);
            }
        }

        return picked;
    }

    /// <summary>Brings the last of them in once the others are known, at one of their places that the player can't see.</summary>
    private void StepLast(HuntDef hunt)
    {
        int last = hunt.Wanted.Length - 1;
        if (!hunt.LastComesLast || _wanted![last] >= 0 || WantedKnown < last)
        {
            return;
        }

        _lastDue = _lastDue < 0.0 ? Seconds + ComesInLimitSeconds : _lastDue;
        List<int> unseen = [];
        int farthest = -1;
        float most = -1f;
        foreach (string id in hunt.Wanted[last].Candidates)
        {
            int figure = FigureIndex(id);
            if (figure < 0)
            {
                continue;
            }

            float metres = Vector3.Distance(Figures.States[figure].Position, Player.Position);
            (farthest, most) = metres > most ? (figure, metres) : (farthest, most);
            if (metres > ComesInMetres && !LooksTowards(Figures.States[figure].Position + Vector3.UnitY * 1.3f))
            {
                unseen.Add(figure);
            }
        }

        int comes = unseen.Count > 0 ? unseen[PickOf(unseen.Count)] : Seconds >= _lastDue ? farthest : -1;
        if (comes < 0)
        {
            return;
        }

        _wanted[last] = comes;
        Figures.States[comes].Absent = false;
        if (hunt.LastRadio.Length > 0)
        {
            Messages.Add(Mission.RadioPrefix + hunt.LastRadio.ToUpperInvariant());
        }
    }

    private bool LooksTowards(Vector3 at)
    {
        Vector2 way = new(at.X - Player.Eye.X, at.Z - Player.Eye.Z), facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        return Vector2.Dot(way, facing) > ComesInCosine * way.Length() && Level.HasLineOfSight(State, Player.Eye, at, Player.Room);
    }

    /// <summary>Picks which prop each marked bag is, and shows the mark on that one only. The others can be scanned too, and are nobody's.</summary>
    private void PickBags(HuntDef hunt)
    {
        List<int> props = [], of = [];
        for (int bag = 0; bag < hunt.Bags.Length; bag++)
        {
            string[] all = hunt.Bags[bag].Candidates;
            int picked = PickOf(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                int prop = PropIndex(all[i]);
                foreach (int mark in PropsNamed(all[i] + WantedBagDef.Mark))
                {
                    State.PropGone[mark] = i != picked;
                }

                foreach (int plain in PropsNamed(all[i] + WantedBagDef.Plain))
                {
                    State.PropGone[plain] = i == picked;
                }

                if (prop >= 0 && IsAskedFor(hunt.Bags[bag].Id))
                {
                    props.Add(prop);
                    of.Add(i == picked ? bag : -1);
                }
            }
        }

        (_bags, _bagOf, _bagKnown) = ([.. props], [.. of], new bool[props.Count]);
    }
}
