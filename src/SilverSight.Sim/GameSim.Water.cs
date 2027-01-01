using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Water deep enough to swim in (R64, D-654; RoomDef.WaterY): the breath the player has, what their hands can do, and who can see
// them. How the body moves in it is PlayerBody's. A tide (GameSim.Tide.cs) is another thing: that one is waded, never swum.
// Every number is a first guess.
public sealed partial class GameSim
{
    /// <summary>Seconds of air in a full breath, how fast it comes back above water, per second, and when it is said to be running out.</summary>
    public const float AirFullSeconds = 40f, AirBackPerSecond = 20f, AirLowSeconds = 10f;

    /// <summary>Health lost for each second without air.</summary>
    public const float NoAirHarmPerSecond = 12f;

    /// <summary>Water deeper than this over the feet slows somebody walking in it, in metres, and to what share of their pace.</summary>
    public const float WadeFromMetres = 0.35f, WadingScale = 0.6f;

    /// <summary>
    /// Going in faster than this makes a splash, in metres a second, and how far off guards hear it, in metres for each metre a second: about 9
    /// for a step off a dock, and 28 for a dive from three storeys. Down a ladder there is none.
    /// </summary>
    public const float SplashSpeed = 4f, SplashMetresPerSpeed = 1.5f;

    /// <summary>One splash counts for this many seconds of footsteps: enough to make anybody who hears it come and look.</summary>
    private const float SplashCountsSeconds = 3f;

    /// <summary>How high over the water a splash is heard from, in metres: clear of the edge of whatever bank is round it.</summary>
    private const float SplashHeight = 0.8f;

    /// <summary>What hands cannot do in the water, whatever is in them.</summary>
    private const CommandButtons NotInWater = CommandButtons.Melee | CommandButtons.Holster | CommandButtons.NextWeapon | CommandButtons.PreviousWeapon | CommandButtons.Gadget;

    private bool? _hasDeepWater;
    private bool _handsInWater, _airLowSaid;
    private int _heldBeforeWater = -1;
    private int _takeUpAgain = -1;

    /// <summary>Whether any room of this level has water to swim in.</summary>
    public bool HasDeepWater => _hasDeepWater ??= Level.Rooms.Any(room => room.Def.WaterY is not null);

    /// <summary>True while the water is over the player's eyes: nobody sees them, no round reaches them, and their breath runs down.</summary>
    public bool Submerged { get; private set; }

    /// <summary>Seconds of air left.</summary>
    public float BreathSeconds { get; private set; } = AirFullSeconds;

    /// <summary>The height of the water in the room a point is in, or null where it is dry or the point is above it.</summary>
    public float? WaterOver(Vector3 point, int roomHint = -1)
    {
        int room = HasDeepWater ? Level.FindRoom(point, roomHint) : -1;
        return room >= 0 && Level.Rooms[room].Def.WaterY is float surface && surface > point.Y ? surface : null;
    }

    /// <summary>
    /// In the water the harpoon gun comes to hand by itself, if it is carried, and anything else is put away; out of it, what was
    /// held before comes back. So nobody is caught under there with a gun that won't fire.
    /// </summary>
    private PlayerCommand HandsInWater(in PlayerCommand acted)
    {
        if (!HasDeepWater)
        {
            return acted;
        }

        if (!Player.Swimming)
        {
            if (_handsInWater)
            {
                _handsInWater = false;
                _takeUpAgain = _heldBeforeWater;
                if (_heldBeforeWater < 0)
                {
                    Weapons.PutAway();
                }
            }

            if (_takeUpAgain < 0)
            {
                return acted;
            }

            // Asked for once: whatever the player asks for after that is theirs.
            int again = _takeUpAgain;
            _takeUpAgain = -1;
            return acted.SelectWeapon != 0 ? acted : acted with { SelectWeapon = again + 1 };
        }

        int harpoon = Weapons.SlotOf(Arsenal.HarpoonGun.Id);
        if (!_handsInWater)
        {
            _handsInWater = true;
            _heldBeforeWater = Weapons.Phase == WeaponPhase.Holstered ? -1 : Weapons.CurrentIndex;
            _takeUpAgain = -1;
        }

        bool inHand = harpoon >= 0 && Weapons.CurrentIndex == harpoon && Weapons.Phase != WeaponPhase.Holstered;
        if (harpoon < 0)
        {
            Weapons.PutAway();
        }

        CommandButtons never = inHand ? NotInWater : NotInWater | CommandButtons.Fire | CommandButtons.Aim | CommandButtons.Reload;
        return acted with { Buttons = acted.Buttons & ~never, SelectWeapon = harpoon >= 0 && !inHand ? harpoon + 1 : 0 };
    }

    /// <summary>After the player has moved: how deep they are, their breath, and the splash of going in.</summary>
    private void StepWater(float stepSeconds, bool wasSwimming, float cameInAt)
    {
        if (!HasDeepWater)
        {
            return;
        }

        float? surface = Player.Room >= 0 ? Level.Rooms[Player.Room].Def.WaterY : null;
        WaterDepth = surface is float over ? MathF.Max(0f, over - Player.Position.Y) : 0f;
        WadeScale = !Player.Swimming && WaterDepth > WadeFromMetres ? WadingScale : 1f;
        if (Player.Swimming && !wasSwimming && cameInAt > SplashSpeed)
        {
            Vector3 at = Player.Position with { Y = surface ?? Player.Position.Y };
            Events.Add(new SimEvent(SimEventKind.WentIn, -1, at, cameInAt));
            Guards.OnNoise(at + Vector3.UnitY * SplashHeight, Player.Room, cameInAt * SplashMetresPerSpeed, gunshot: false, SplashCountsSeconds);
        }

        bool under = !PlayerDead && surface is float top && top > Player.Eye.Y;
        if (under != Submerged)
        {
            Submerged = under;
            Events.Add(new SimEvent(under ? SimEventKind.WentUnder : SimEventKind.CameUp, -1, Player.Eye, BreathSeconds));
        }

        if (!under)
        {
            BreathSeconds = MathF.Min(AirFullSeconds, BreathSeconds + AirBackPerSecond * stepSeconds);
            _airLowSaid &= BreathSeconds <= AirLowSeconds;
            _noAirIn = DrownEverySeconds;
            return;
        }

        BreathSeconds = MathF.Max(0f, BreathSeconds - stepSeconds);
        if (!_airLowSaid && BreathSeconds <= AirLowSeconds)
        {
            _airLowSaid = true;
            Messages.Add("RUNNING OUT OF AIR");
            Events.Add(new SimEvent(SimEventKind.AirLow, -1, Player.Eye));
        }

        if (BreathSeconds > 0f)
        {
            return;
        }

        _noAirIn -= stepSeconds;
        if (_noAirIn <= 0f)
        {
            _noAirIn = DrownEverySeconds;
            HurtPlayer(NoAirHarmPerSecond * DrownEverySeconds, Vector3.UnitY, Player.Eye, wound: false, DeathCauses.Drowning);
        }
    }

    private float _noAirIn = DrownEverySeconds;
}
