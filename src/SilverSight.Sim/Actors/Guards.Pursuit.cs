using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// The men of a pursuit (STREETS, R42; PursuitDef): two who follow on foot with their guns put away, and a
// pool who arrive out of sight, and who can be used again once they are down or left behind. When and where
// is GameSim.Pursuit.cs's to say.
public sealed partial class Guards
{
    /// <summary>Seconds between a follower working out the way to the player afresh.</summary>
    private const float TailReplanSeconds = 0.5f;

    /// <summary>How much further than his distance the player gets before a follower who has stopped sets off again, in metres.</summary>
    private const float TailSlackMetres = 1.5f;

    /// <summary>How near the player a man who is down must not be to be used again, in metres, however well hidden he lies.</summary>
    public const float ReuseMetres = 15f;

    /// <summary>Has a man follow the player on foot, his gun out of sight, noticing nothing: he already knows who they are.</summary>
    public void Tail(int index, float metres, float speed)
    {
        GuardState guard = _guards[index];
        guard.Tailing = true;
        guard.TailMetres = metres;
        guard.TailSpeed = speed;
        _figures.SetGun(guard.Figure, null);
    }

    /// <summary>The pretence is over: a follower draws and comes for the player.</summary>
    public void StopTailing(int index, Vector3 towards, int room)
    {
        GuardState guard = _guards[index];
        if (!guard.Tailing)
        {
            return;
        }

        guard.Tailing = false;
        if (!_figures.States[guard.Figure].IsDown)
        {
            _figures.SetGun(guard.Figure, guard.Gun);
            Hunt(index, towards, room);
        }
    }

    private void StepTail(int index, in PlayerSeen player, float stepSeconds)
    {
        GuardState guard = _guards[index];
        Vector3 to = player.Feet - _figures.States[guard.Figure].Position;
        float gap = MathF.Sqrt(to.X * to.X + to.Z * to.Z);
        if (guard.TailMetres <= 0f || gap < guard.TailMetres || player.Room < 0)
        {
            Halt(index);
            if (guard.TailMetres > 0f)
            {
                Face(index, player.Feet);
            }

            return;
        }

        guard.ReplanIn -= stepSeconds;
        bool walking = guard.WishSpeed > 0f && !guard.Path.Done;
        if (guard.ReplanIn <= 0f && (walking || gap > guard.TailMetres + TailSlackMetres))
        {
            guard.ReplanIn = TailReplanSeconds;
            GoTo(index, player.Feet, guard.TailSpeed);
        }
    }

    /// <summary>
    /// Whether a man could stand at a place without the player seeing him there: neither his head nor his
    /// shins, wherever they happen to be looking, and not near.
    /// </summary>
    public bool HiddenFrom(in PlayerSeen player, Vector3 feet, int room, float clearMetres) =>
        Vector3.DistanceSquared(feet, player.Feet) >= clearMetres * clearMetres
        && !_level.HasLineOfSight(_state, feet + Vector3.UnitY * Tuning.EyeHeight, player.Eye, room)
        && !_level.HasLineOfSight(_state, feet + Vector3.UnitY * LateShinMetres, player.Eye, room);

    /// <summary>
    /// Brings one of a pool of men into the level at a place, running for the player. A man who has not been
    /// used comes first; failing that, one who lies where the player cannot see him. Returns who it was, or −1.
    /// </summary>
    /// <param name="wave">The pool's <see cref="GuardDef.Wave"/> number.</param>
    /// <param name="at">Where he arrives. The caller has seen to it that it is hidden.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="player">What can be known of the player.</param>
    public int CallFrom(int wave, Vector3 at, int room, in PlayerSeen player)
    {
        int who = -1;
        for (int i = 0; i < _guards.Length && who < 0; i++)
        {
            who = _guards[i].Wave == wave && _guards[i].Mind == GuardMind.Reserve ? i : -1;
        }

        for (int i = 0; i < _guards.Length && who < 0; i++)
        {
            FigureState body = _figures.States[_guards[i].Figure];
            who = _guards[i].Wave == wave && _guards[i].Mind == GuardMind.Down && !_guards[i].Posed && HiddenFrom(player, body.Position, body.Room, ReuseMetres) ? i : -1;
        }

        if (who < 0)
        {
            return -1;
        }

        Renew(who);
        GuardState guard = _guards[who];
        Vector3 to = player.Feet - at;
        _figures.Place(guard.Figure, at, MathF.Atan2(-to.X, -to.Z), room);
        _figures.RememberPlace(guard.Figure);
        _figures.States[guard.Figure].Absent = false;
        guard.Mind = GuardMind.Post;
        Hunt(who, player.Feet, player.Room);
        return who;
    }

    /// <summary>Takes men of a pool who have been left behind, up and out of the player's sight, out of the level until wanted again. Returns how many.</summary>
    public int DropLeftBehind(int wave, in PlayerSeen player, float metres)
    {
        int dropped = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (guard.Wave == wave && guard.Mind is not (GuardMind.Reserve or GuardMind.Down) && !body.IsDown && !body.Absent && HiddenFrom(player, body.Position, body.Room, metres))
            {
                Renew(i);
                dropped++;
            }
        }

        return dropped;
    }

    /// <summary>
    /// Makes a man as he was at the start: whole, armed, knowing nothing, and waiting out of the level. His
    /// gun, if it still lies where he fell, goes with him.
    /// </summary>
    private void Renew(int index)
    {
        GuardState old = _guards[index];
        if (old.Mind is not (GuardMind.Down or GuardMind.Reserve))
        {
            // He may be one of a few sent somewhere, or in the middle of a burst: let go of all that first.
            GoDown(index);
        }

        for (int i = 0; i < _looseCount; i++)
        {
            if (_looseGuns[i].Owner == index)
            {
                _looseGuns[i] = _looseGuns[i] with { There = false };
            }
        }

        FigureDef def = _level.Figures[old.Figure].Def;
        _figures.Renew(old.Figure);
        _bodyKnown[old.Figure] = false;
        foreach (GuardState other in _guards)
        {
            other.BodiesSeen[old.Figure] = false;
        }

        GuardState guard = Issue(old.Figure, def);
        guard.Mind = GuardMind.Reserve;
        _guards[index] = guard;
        _figures.States[old.Figure].Absent = true;
    }

    /// <summary>A guard as the level has him: his gun and its rounds, his health, his grenades.</summary>
    private GuardState Issue(int figure, FigureDef def)
    {
        GuardDef kind = def.Guard!;
        GuardState guard = new(figure, def);
        _figures.Play(figure, Poses.Find("idle"), 0f);
        guard.Gun = kind.Gun ?? (kind.Kind == GuardKind.Officer ? _level.Def.OfficerGun : _level.Def.SoldierGun);
        Weapons.WeaponDefinition? issued = Weapons.Arsenal.Find(guard.Gun);
        guard.FullMagazine = issued?.MagazineSize ?? (kind.Kind == GuardKind.Officer ? PistolRounds : RifleRounds);
        guard.HeavyGun = issued?.Ammo == Weapons.AmmoKind.Magnum;
        _figures.SetGun(figure, guard.Gun);
        _figures.States[figure].Health = Figures.FullHealth * Tuning.HealthScale * kind.Health;
        guard.HabitIn = Tuning.HabitGapMin + (Tuning.HabitGapMax - Tuning.HabitGapMin) * _random.NextFloat();
        guard.Magazine = guard.FullMagazine;
        guard.Grenades = kind.Kind == GuardKind.Officer || kind.Dummy || kind.Performs ? 0 : Tuning.GrenadesEach;
        guard.BodiesSeen = new bool[_level.Figures.Count];
        guard.Wave = kind.Wave;
        if (kind.Watcher || kind.Unarmed)
        {
            _figures.SetGun(figure, null);
            guard.Armed = false;
            guard.Grenades = 0;
            guard.Performing = kind.Watcher;
        }

        return guard;
    }
}
