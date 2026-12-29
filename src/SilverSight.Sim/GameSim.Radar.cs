using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The scanner in the hand (HuntDef; AIRPORT). It feels metal: security has as much of it on them as the people wanted, so it
// says where to look and never who it is. Held on a face, it knows whose it is.
public sealed partial class GameSim
{
    /// <summary>The slowest and quickest the radar beeps, in seconds between beeps: at the edge of its reach, and beside the metal.</summary>
    public const float BeepSlowSeconds = 1.3f, BeepFastSeconds = 0.13f;

    /// <summary>How squarely the player must face the metal for the higher note, and a face to scan it, as cosines.</summary>
    public const float RadarFacingCosine = 0.94f, ScanConeCosine = 0.985f;

    /// <summary>How far round towards the front of somebody the player must be to scan their face, as a cosine: just behind a true profile still counts. A first guess.</summary>
    public const float ScanFaceCosine = -0.1f;

    // The bags that can be scanned, and which of the mission's each is: −1 for somebody else's.
    private int[] _metal = [], _bags = [], _bagOf = [];
    private bool[] _bagKnown = [], _faceSeen = [];
    private float _beepIn, _scanFor;
    private int _scanOf = -1;
    private bool _scanSpent;

    /// <summary>What the scanner would do, or is doing, to the face or bag in front of it.</summary>
    public UsePrompt ScanPrompt { get; private set; } = UsePrompt.None;

    /// <summary>How near the nearest metal is, 0 for out of reach to 1 for beside the player; and whether the player faces it. Zero with the scanner away.</summary>
    public float RadarNear { get; private set; }

    /// <inheritdoc cref="RadarNear"/>
    public bool RadarFaced { get; private set; }

    /// <summary>True while the scanner is in the player's hand.</summary>
    public bool ScannerUp => Hunt is HuntDef hunt && Weapons.Phase == WeaponPhase.Ready && Weapons.Current?.Definition.Id == hunt.Tool;

    /// <summary>How many faces have been scanned that nobody wanted.</summary>
    public int WrongFaces { get; private set; }

    /// <summary>Whether somebody wanted is known, or a marked bag tagged, by id.</summary>
    public bool IsTagged(string id)
    {
        for (int i = 0; Hunt is HuntDef hunt && i < hunt.Wanted.Length; i++)
        {
            if (hunt.Wanted[i].Who == id)
            {
                return WantedNow(i) != WantedStage.About;
            }
        }

        for (int i = 0; Hunt is HuntDef asked && i < _bags.Length; i++)
        {
            if (_bagOf[i] >= 0 && asked.Bags[_bagOf[i]].Id == id)
            {
                return _bagKnown[i];
            }
        }

        return false;
    }

    private void SetUpRadar(HuntDef hunt)
    {
        _metal = [.. hunt.Metal.Select(FigureIndex).Where(figure => figure >= 0)];
        PickBags(hunt);
        _faceSeen = new bool[Level.Figures.Count];
    }

    /// <summary>Whether something is to be tagged at this clearance: a bag nobody asks for is only a bag.</summary>
    private bool IsAskedFor(string id)
    {
        foreach (ObjectiveDef objective in Level.Def.Mission!.Objectives)
        {
            if (objective.Kind == ObjectiveKind.Tag && Mission.Has(objective.Id) && Array.IndexOf(objective.Targets, id) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private void StepRadar(HuntDef hunt, bool triggerHeld, float stepSeconds)
    {
        ScanPrompt = UsePrompt.None;
        RadarNear = 0f;
        RadarFaced = false;
        _scanSpent &= triggerHeld;
        if (!ScannerUp)
        {
            _scanOf = -1;
            _scanFor = 0f;
            _beepIn = 0f;
            return;
        }

        FeelForMetal(hunt, stepSeconds);
        Scan(hunt, triggerHeld, stepSeconds);
    }

    private void FeelForMetal(HuntDef hunt, float stepSeconds)
    {
        float best = hunt.RadarMetres;
        Vector3 at = default;
        void Feel(Vector3 position)
        {
            float distance = Vector3.Distance(position, Player.Position);
            if (distance < best)
            {
                (best, at) = (distance, position);
            }
        }

        // Once the shooting starts there is a gun on everybody, and all it is any use for is the bags.
        for (int i = 0; i < _wanted!.Length && !_publicOver; i++)
        {
            // Whoever is known already is off the list; the one who runs is easy enough to see.
            if (_wanted[i] >= 0 && _wantedStage[i] == WantedStage.About && !Figures.States[_wanted[i]].Absent)
            {
                Feel(Figures.States[_wanted[i]].Position);
            }
        }

        for (int i = 0; i < _metal.Length && !_publicOver; i++)
        {
            if (Figures.States[_metal[i]] is { IsDown: false, Absent: false } body)
            {
                Feel(body.Position);
            }
        }

        for (int i = 0; i < _bags.Length; i++)
        {
            if (!_bagKnown[i] && _bagOf[i] >= 0)
            {
                PropDef bag = Level.Props[_bags[i]].Def;
                Feel(((bag.Min + bag.Max) / 2f) with { Y = bag.Min.Y });
            }
        }

        if (best >= hunt.RadarMetres)
        {
            _beepIn = 0f;
            return;
        }

        RadarNear = 1f - best / hunt.RadarMetres;
        Vector3 to = at - Player.Position;
        Vector2 way = new(to.X, to.Z);
        RadarFaced = way.LengthSquared() < 0.25f || Vector2.Dot(Vector2.Normalize(way), new Vector2(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw))) > RadarFacingCosine;
        _beepIn -= stepSeconds;
        if (_beepIn <= 0f)
        {
            _beepIn = BeepFastSeconds + (BeepSlowSeconds - BeepFastSeconds) * MathF.Pow(1f - RadarNear, 1.4f);
            Events.Add(new SimEvent(SimEventKind.RadarBeep, -1, Player.Eye, RadarNear, Detail: RadarFaced ? 1 : 0));
        }
    }

    /// <summary>The face or bag nearest the middle of the view: figures by index, bags after them.</summary>
    private int ScanTarget(HuntDef hunt)
    {
        Vector3 eye = ViewEye, aim = Spectator.Forward(Player.Yaw, Player.Pitch);
        int eyeRoom = Level.FindRoom(eye, Player.Room), best = -1;
        float most = ScanConeCosine;
        void Try(int which, Vector3 at)
        {
            Vector3 to = at - eye;
            float distance = to.Length();
            float cosine = distance > 0.05f ? Vector3.Dot(to / distance, aim) : 1f;

            // Close to, a face fills more of the view.
            if (distance <= hunt.ScanMetres && cosine > most - 0.06f * Math.Clamp(1f - distance / 2.5f, 0f, 1f) && Level.HasLineOfSight(State, eye, at, eyeRoom))
            {
                (best, most) = (which, MathF.Max(cosine, most));
            }
        }

        for (int i = 0; i < People.All.Count && !_publicOver; i++)
        {
            int figure = People.All[i].Figure;
            FigureState body = Figures.States[figure];
            if (!body.IsDown && !body.Absent && People.All[i].State is PersonState.Calm)
            {
                Try(figure, body.Position + Vector3.UnitY * (People.All[i].Def.Clip == "sit" ? 1.15f : 1.58f));
            }
        }

        for (int i = 0; i < _bags.Length; i++)
        {
            PropDef bag = Level.Props[_bags[i]].Def;
            Try(Level.Figures.Count + i, ((bag.Min + bag.Max) / 2f) with { Y = bag.Max.Y + 0.05f });
        }

        return best;
    }

    /// <summary>Whether the player is on the side of somebody that their face is on, a profile included.</summary>
    private bool FaceIsTowards(int figure)
    {
        FigureState body = Figures.States[figure];
        Vector2 to = new(ViewEye.X - body.Position.X, ViewEye.Z - body.Position.Z);
        return Vector2.Dot(to, new Vector2(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw))) >= ScanFaceCosine * to.Length();
    }

    private void Scan(HuntDef hunt, bool triggerHeld, float stepSeconds)
    {
        int target = ScanTarget(hunt), bag = target - Level.Figures.Count;
        if (target != _scanOf)
        {
            _scanOf = target;
            _scanFor = 0f;
        }

        if (target < 0)
        {
            return;
        }

        int wanted = bag < 0 ? Array.IndexOf(_wanted!, target) : -1;
        bool known = bag >= 0 ? _bagKnown[bag] : wanted >= 0 && _wantedStage[wanted] != WantedStage.About;
        if (known || (bag < 0 && _faceSeen[target]))
        {
            ScanPrompt = new UsePrompt(bag >= 0 && _bagOf[bag] < 0 ? "NOT ONE OF THEIRS" : known ? "TAGGED" : "NOT ON THE LIST", 0f, false);
            return;
        }

        // Nobody has been told yet who is who, and a wrong face costs.
        if (bag < 0 && hunt.After is string first && Mission.StateOf(first) != ObjectiveState.Done)
        {
            _scanFor = 0f;
            ScanPrompt = new UsePrompt(hunt.NotYet, 0f, false);
            return;
        }

        // A face, and not the back of a head.
        if (bag < 0 && !FaceIsTowards(target))
        {
            _scanFor = 0f;
            ScanPrompt = new UsePrompt("IT NEEDS TO SEE THEIR FACE", 0f, false);
            return;
        }

        if (!triggerHeld || _scanSpent)
        {
            _scanFor = 0f;
            ScanPrompt = new UsePrompt(bag >= 0 ? "HOLD FIRE: SCAN THE BAG" : "HOLD FIRE: SCAN THEIR FACE", 0f, true);
            return;
        }

        _scanFor += stepSeconds;
        ScanPrompt = new UsePrompt("SCANNING", MathF.Min(1f, _scanFor / hunt.ScanSeconds), true);
        if (_scanFor < hunt.ScanSeconds)
        {
            return;
        }

        _scanSpent = true;
        _scanFor = 0f;
        Vector3 at = bag >= 0 ? (Level.Props[_bags[bag]].Def.Min + Level.Props[_bags[bag]].Def.Max) / 2f : Figures.StrikePoint(target);
        Events.Add(new SimEvent(SimEventKind.FaceScanned, bag >= 0 ? -1 : target, at, (bag >= 0 ? _bagOf[bag] >= 0 : wanted >= 0) ? 1f : 0f));
        if (bag >= 0)
        {
            // A wrong bag costs nothing: nobody is watching, and there are enough people shooting.
            _bagKnown[bag] = true;
            Messages.Add(_bagOf[bag] < 0 ? "NOT ONE OF THEIRS" : $"BAG TAGGED: {hunt.Bags.Count(each => IsTagged(each.Id))} OF {hunt.Bags.Length}");
            return;
        }

        if (wanted >= 0)
        {
            WantedKnown++;
            Become(wanted, WantedStage.Known);
            Messages.Add($"MATCH: COURIER {WantedKnown} OF {_wanted!.Length}");
            return;
        }

        _faceSeen[target] = true;
        WrongFaces++;
        Suspicion += hunt.WrongScan[Math.Min(Mission.Rank, hunt.WrongScan.Length - 1)];
        if (Suspicion >= 1f)
        {
            Suspicion = 1f;
            Caught(hunt);
            return;
        }

        Messages.Add("NO MATCH: SECURITY IS WATCHING YOU");
    }
}
