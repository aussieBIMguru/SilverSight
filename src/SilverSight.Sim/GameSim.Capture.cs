using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Held at gunpoint, and freed (CaptureDef; HAVEN, R57), and the man who runs from it (FugitiveDef). Walking the cast to their marks
// is shared with being taken for good (GameSim.Offer.cs).
public sealed partial class GameSim
{
    /// <summary>Above this speed somebody going to a mark runs, in metres a second.</summary>
    private const float MarkRunsAbove = 2.6f;

    /// <summary>How fast the player is turned to whoever matters, in degrees a second. A first guess.</summary>
    private const float CaptureTurnDegreesPerSecond = 160f;

    /// <summary>How fast whoever does the shooting swings from one to the next, in radians a second: quick, and still to be seen. And how long before the first shot they begin to, in seconds. First guesses.</summary>
    public const float CaptureAimTurnSpeed = 4.5f;

    /// <inheritdoc cref="CaptureAimTurnSpeed"/>
    private const float CaptureAimsBefore = 0.35f;

    /// <summary>For how long a door that is to open in the scene is tried, in seconds, should it be shutting just then.</summary>
    private const float CaptureDoorTriesSeconds = 1f;

    private int[]? _captureCast;
    private bool[] _captureThere = [];
    private int _captureLine, _captureShot, _fugitive = -2, _fugitiveRun, _fugitiveLeg, _fugitiveLine;
    private bool _fugitiveRunning;

    // What the player is pressing, whether or not it is theirs to do anything with.
    private CommandButtons _commanded;
    private double _fugitiveSince;

    /// <summary>True while the player is held.</summary>
    public bool Captive { get; private set; }

    /// <summary>True once they have been, and it is over.</summary>
    public bool CaptureOver { get; private set; }

    /// <summary>Seconds since it began.</summary>
    public float CaptureSeconds { get; private set; }

    /// <summary>True for a player who has sat through the scene before, who may go straight on to the end of it. Set by whoever keeps their file.</summary>
    public bool CaptureSeenBefore { get; set; }

    /// <summary>How many of their runs the fugitive has begun.</summary>
    public int FugitiveRuns { get; private set; }

    /// <summary>What the body does while the controls are not the player's: walks to a spot, and stands.</summary>
    private PlayerCommand WalkedTo(Vector2 stand)
    {
        Vector2 to = stand - Flat(Player.Position);
        if (to.Length() < TakenThereMetres)
        {
            return PlayerCommand.Idle;
        }

        // Turned from the world's directions to the player's own: right, and ahead.
        to = Vector2.Normalize(to) * TakenWalk;
        (float sin, float cos) = MathF.SinCos(Player.Yaw);
        return PlayerCommand.Idle with { Move = new Vector2(to.X * cos - to.Y * sin, -to.X * sin - to.Y * cos) };
    }

    private void StepCapture(float stepSeconds)
    {
        if (Level.Def.Mission?.Capture is not CaptureDef def || CaptureOver)
        {
            return;
        }

        if (_captureCast is null)
        {
            _captureCast = [.. def.Cast.Select(one => FigureIndex(one.Who))];
            _captureThere = new bool[_captureCast.Length];
            foreach (int figure in _captureCast)
            {
                if (figure >= 0)
                {
                    Figures.States[figure].Absent = true;
                }
            }
        }

        if (!Captive)
        {
            if (PlayerDead || !PlayerIn(def.Room) || (def.Box.Length == 4 && !PlayerWithin(def.Box, [])) || Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                return;
            }

            Captive = true;
            ClearTheLevel();
            Weapons.StartHolstered();
            Events.Add(new SimEvent(SimEventKind.TakenBegan, -1, Player.Position));
            for (int i = 0; i < _captureCast.Length; i++)
            {
                BringOn(_captureCast[i], def.Cast[i].Gun);
            }
        }

        CaptureSeconds += stepSeconds;
        StepCaptureSkip(def, _captureCast);
        if (CaptureSeconds >= def.DoorShutsAt)
        {
            ShutAndLock(def.Door);
        }

        for (int i = 0; i < _captureCast.Length; i++)
        {
            int figure = _captureCast[i];
            TakenCast one = def.Cast[i];
            if (figure < 0 || CaptureSeconds < one.At || Figures.States[figure].IsDown || (figure == _fugitive && FugitiveRuns > 0))
            {
                continue;
            }

            RememberStill(figure);
            float yaw = YawTo(Figures.States[figure].Position, Player.Position);
            _captureThere[i] = _captureThere[i] || WalkToMark(figure, one.Mark, CastWalkSpeed, one.Gun is null ? null : yaw, stepSeconds);

            // Once the shooting has begun, whoever is doing it has something better to look at than the player: the next they are to hit, or the last.
            int aim = AimsFor(def, one.Who);
            if (_captureThere[i] && aim >= 0)
            {
                TurnFigure(figure, YawTo(Figures.States[figure].Position, Figures.States[aim].Position), stepSeconds, CaptureAimTurnSpeed);
            }
            else if (_captureThere[i] && _captureShot == 0)
            {
                TurnFigure(figure, yaw, stepSeconds);
            }
        }

        foreach (CaptureDoor one in def.Opens)
        {
            if (CaptureSeconds >= one.At && CaptureSeconds < one.At + CaptureDoorTriesSeconds && Gear.Devices.DoorNear(Level, one.Door, Player.Position.Y) is >= 0 and int door && Doors.Phase(door) == DoorPhase.Closed)
            {
                Doors.Use(door, Events);
            }
        }

        int look = def.Looks.Length - 1;
        while (look >= 0 && CaptureSeconds < def.Looks[look].At)
        {
            look--;
        }

        if (look >= 0 && FigureIndex(def.Looks[look].Who) is >= 0 and int whom)
        {
            TurnPlayerTo(Figures.States[whom].Position + Vector3.UnitY * CastMouth, CaptureTurnDegreesPerSecond, stepSeconds);
        }

        while (_captureLine < def.Lines.Length && CaptureSeconds >= def.Lines[_captureLine].At)
        {
            SayTaken(def.Lines[_captureLine++]);
        }

        while (_captureShot < def.Shots.Length && CaptureSeconds >= def.Shots[_captureShot].At)
        {
            CaptureShot shot = def.Shots[_captureShot++];
            if (FigureIndex(shot.By) is >= 0 and int by && FigureIndex(shot.Hits) is >= 0 and int hit)
            {
                SureShot(by, hit, shot.Kills);
                if (!shot.Kills)
                {
                    Figures.SetArms(hit, StoryClips.HoldsArm);
                }
            }
        }

        if (CaptureSeconds >= def.EndSeconds)
        {
            (Captive, CaptureOver) = (false, true);
            _heldOutByScene.Add(def.Objective);
            Weapons.DrawAgain();
        }
    }

    /// <summary>
    /// Going straight on to its last words, for somebody who has sat through it before: asked twice, as a scene is (<see cref="StepSkip"/>).
    /// Everybody is stood on their mark, and what was still to be said on the way there is not said.
    /// </summary>
    private void StepCaptureSkip(CaptureDef def, int[] cast)
    {
        ScenePrompt = UsePrompt.None;
        CommandButtons fresh = _commanded & ~_sceneButtons;
        _sceneButtons = _commanded;
        if (!CaptureSeenBefore || CaptureSeconds >= def.SkipsTo)
        {
            return;
        }

        if ((fresh & CommandButtons.Use) == 0 || Seconds >= _skipOfferedUntil)
        {
            _skipOfferedUntil = fresh != CommandButtons.None ? Seconds + SkipOfferSeconds : _skipOfferedUntil;
            ScenePrompt = Seconds < _skipOfferedUntil ? new UsePrompt("SKIP THIS", 0f, true) : UsePrompt.None;
            return;
        }

        CaptureSeconds = def.SkipsTo;
        while (_captureLine < def.Lines.Length && def.Lines[_captureLine].At < def.SkipsTo)
        {
            _captureLine++;
        }

        Player.Place(Level, new Vector3(def.Stand.X, Player.Position.Y, def.Stand.Y), Player.Yaw);
        for (int i = 0; i < cast.Length; i++)
        {
            if (cast[i] < 0 || def.Cast[i].At > def.SkipsTo)
            {
                continue;
            }

            Vector3 mark = new(def.Cast[i].Mark.X, Figures.States[cast[i]].Position.Y, def.Cast[i].Mark.Y);
            Figures.Place(cast[i], mark, YawTo(mark, Player.Position), Level.FindRoom(mark + Vector3.UnitY * 0.5f, Player.Room));
            Figures.Play(cast[i], Poses.Find("idle"), 0f);
            _captureThere[i] = true;
        }
    }

    /// <summary>The figure somebody in the scene is turning a gun on: their next to shoot, once it is nearly time or they have begun; then the last they shot. −1 for nobody yet.</summary>
    private int AimsFor(CaptureDef def, string who)
    {
        int last = -1;
        for (int i = 0; i < def.Shots.Length; i++)
        {
            CaptureShot shot = def.Shots[i];
            if (shot.By != who)
            {
                continue;
            }

            if (i >= _captureShot)
            {
                return last >= 0 || CaptureSeconds >= shot.At - CaptureAimsBefore ? FigureIndex(shot.Hits) : -1;
            }

            last = FigureIndex(shot.Hits);
        }

        return last;
    }

    /// <summary>Somebody who has neither a guard's mind nor a person's has nobody else to note where they were a step ago.</summary>
    private void RememberStill(int figure)
    {
        if (People.PersonOf(figure) is null && Guards.GuardOf(figure) < 0)
        {
            Figures.RememberPlace(figure);
        }
    }

    /// <summary>
    /// One step of somebody's walk to a mark, straight there. True once they are on it. With no facing given they look where they
    /// are going; with one, a gun stays on somebody all the way.
    /// </summary>
    private bool WalkToMark(int figure, Vector2 mark, float speed, float? facing, float stepSeconds)
    {
        FigureState body = Figures.States[figure];
        Vector2 at = Flat(body.Position), to = mark - at;
        float left = to.Length();
        if (left <= CastThereMetres)
        {
            Figures.Play(figure, Poses.Find("idle"), CastStopBlend);
            return true;
        }

        Vector2 next = at + to / left * MathF.Min(left, speed * stepSeconds);
        Gait gait = speed > MarkRunsAbove ? GuardClips.Run : GuardClips.Walk;
        Figures.Play(figure, gait.Clip, CastStepOffBlend, restart: false);
        Figures.SetClipRate(figure, speed / gait.StrideMetres * gait.Clip.Length);
        Figures.Place(figure, new Vector3(next.X, body.Position.Y, next.Y), facing ?? MathF.Atan2(-to.X, -to.Y), Level.FindRoom(new Vector3(next.X, body.Position.Y + 0.5f, next.Y), body.Room));
        return false;
    }

    private void TurnFigure(int figure, float yaw, float stepSeconds, float speed = CastTurnSpeed)
    {
        FigureState body = Figures.States[figure];
        float turn = MathF.IEEERemainder(yaw - body.Yaw, MathF.Tau), most = speed * stepSeconds;
        Figures.Place(figure, body.Position, body.Yaw + Math.Clamp(turn, -most, most), body.Room);
    }

    private void StepFugitive(float stepSeconds)
    {
        if (Level.Def.Mission?.Fugitive is not FugitiveDef def)
        {
            return;
        }

        _fugitive = _fugitive == -2 ? FigureIndex(def.Who) : _fugitive;
        if (_fugitive < 0)
        {
            return;
        }

        FigureState body = Figures.States[_fugitive];
        if (body.IsDown)
        {
            RemarkOnTheSilence();
            return;
        }

        body.Unhurt = Mission.StateOf(def.HurtAfter) != ObjectiveState.Done;
        if (FugitiveRuns == 0 && !RunDue(def.Runs[0]))
        {
            return;
        }

        RememberStill(_fugitive);
        if (!_fugitiveRunning && _fugitiveRun < def.Runs.Length && RunDue(def.Runs[_fugitiveRun]))
        {
            (_fugitiveRunning, _fugitiveLeg) = (true, 0);
            FugitiveRuns++;
        }

        if (_fugitiveRunning)
        {
            Vector2[] way = def.Runs[_fugitiveRun].Way;
            if (_fugitiveLeg > 0 && def.Runs[_fugitiveRun].Shuts is Vector2 behind)
            {
                ShutAndLock(behind);
            }

            if (WalkToMark(_fugitive, way[_fugitiveLeg], def.Speed, null, stepSeconds) && ++_fugitiveLeg >= way.Length)
            {
                _fugitiveRunning = false;
                _fugitiveRun++;
                _fugitiveLine = 0;
                _fugitiveSince = Seconds;
            }

            return;
        }

        TurnFigure(_fugitive, YawTo(body.Position, Player.Position), stepSeconds);
        TakenLine[] lines = def.Runs[_fugitiveRun - 1].Lines;
        while (_fugitiveLine < lines.Length && Seconds - _fugitiveSince >= lines[_fugitiveLine].At)
        {
            // Until the last of them has been said he is in the middle of it, breaths and all.
            string words = lines[_fugitiveLine].Text;
            _fugitiveTalksUntil = _fugitiveLine + 1 < lines.Length ? double.MaxValue : Seconds + words.Length / CutInLettersPerSecond;
            SayTaken(lines[_fugitiveLine++]);
        }
    }

    /// <summary>Seconds from the fugitive being put down in the middle of what they were saying to the partner's word on it: long enough for the silence. A first guess.</summary>
    private const float SilenceSeconds = 0.5f;

    private double _fugitiveTalksUntil, _remarkAt = double.MaxValue;
    private bool _fugitiveFell;

    /// <summary>
    /// Whoever runs is down. If the player did it while they were talking, the partner has something to say about it
    /// (<see cref="PartnerEndDef.CutShort"/>; Gavin, 1 Jan 2027), and the radio waits for that. Their own words stop with them: the game sees to it.
    /// </summary>
    private void RemarkOnTheSilence()
    {
        if (!_fugitiveFell)
        {
            _fugitiveFell = true;
            _remarkAt = Seconds < _fugitiveTalksUntil && !_partnerEnded && PartnerFigure >= 0 ? Seconds + SilenceSeconds : double.MaxValue;
        }

        if (Seconds < _remarkAt)
        {
            return;
        }

        _remarkAt = double.MaxValue;
        string remark = Level.Def.Mission?.Partner?.End?.CutShort ?? string.Empty;
        if (remark.Length > 0 && !IsDown(Level.Def.Mission!.Partner!.Who))
        {
            PartnerSays(remark);
            _airClearAt = Math.Max(_airClearAt, Seconds + remark.Length / CutInLettersPerSecond);
        }
    }

    private bool RunDue(FugitiveRun run) => run.After is string after ? ObjectiveDoneFor(after, run.AfterSeconds) : (Captive || CaptureOver) && CaptureSeconds >= run.AfterSeconds;
}
