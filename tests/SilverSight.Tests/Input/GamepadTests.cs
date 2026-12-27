using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SilverSight.Game.Input;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;
using N = System.Numerics;

namespace SilverSight.Tests.Input;

/// <summary>The gamepad (R9 P3): who has the controls, the lean on the stick, Use that reloads, the shake, and the bindings file.</summary>
public sealed class GamepadTests
{
    private static GamePadState Pad(Vector2 left = default, Vector2 right = default, float leftTrigger = 0f, float rightTrigger = 0f, params Buttons[] held) =>
        new(left, right, leftTrigger, rightTrigger, held);

    [Fact]
    public void WhoeverTouchedLast_HasTheControls_AndADriftingStickDoesNotCount()
    {
        KeyboardState noKeys = new();
        MouseState stillMouse = new();

        Assert.True(CommandReader.PadWasTouched(false, noKeys, stillMouse, Point.Zero, Pad(right: new Vector2(0.6f, 0f))));
        Assert.True(CommandReader.PadWasTouched(false, noKeys, stillMouse, Point.Zero, Pad(held: Buttons.A)));
        Assert.True(CommandReader.PadWasTouched(false, noKeys, stillMouse, Point.Zero, Pad(rightTrigger: 0.8f)));

        // A stick resting a little off centre changes nothing, either way.
        Assert.False(CommandReader.PadWasTouched(false, noKeys, stillMouse, Point.Zero, Pad(left: new Vector2(0.15f, 0.1f))));
        Assert.True(CommandReader.PadWasTouched(true, noKeys, stillMouse, Point.Zero, Pad(left: new Vector2(0.15f, 0.1f))));

        // The mouse or a key takes it back, even with a stick held over.
        Assert.False(CommandReader.PadWasTouched(true, noKeys, stillMouse, new Point(3, 0), Pad(right: new Vector2(1f, 0f))));
        Assert.False(CommandReader.PadWasTouched(true, new KeyboardState(Keys.W), stillMouse, Point.Zero, Pad()));
    }

    [Fact]
    public void WhileAiming_TheLeftStickPushedOver_Leans_AndDoesNotSidestep()
    {
        N.Vector2 over = new(0.9f, 0.3f);

        (CommandButtons lean, N.Vector2 move) = CommandReader.StickLean(padAiming: true, over, over);
        Assert.Equal(CommandButtons.LeanRight, lean);
        Assert.Equal(new N.Vector2(0f, 0.3f), move);

        Assert.Equal(CommandButtons.LeanLeft, CommandReader.StickLean(true, new N.Vector2(-0.8f, 0f), default).Lean);

        // Not aiming, or only nudged: it is still a sidestep.
        Assert.Equal((CommandButtons.None, over), CommandReader.StickLean(false, over, over));
        N.Vector2 nudge = new(0.4f, 0f);
        Assert.Equal((CommandButtons.None, nudge), CommandReader.StickLean(true, nudge, nudge));
    }

    [Fact]
    public void OnAGamepad_UseReloads_WhenThereIsNothingInReachToUse()
    {
        GameSim Shot(bool pad)
        {
            Level level = Hall(b => b.Button("b", "hall", new N.Vector3(20f, 1.3f, 0.03f), ButtonAction.Heal, "button_heal"));
            GameSim sim = new(level, new N.Vector3(30f, 0f, 5f), 0f) { UseAlsoReloads = pad };
            Run(sim, 0.6f);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
            Run(sim, 0.4f);
            return sim;
        }

        PlayerCommand use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

        GameSim pad = Shot(pad: true);
        pad.Step(use, Step);
        pad.Step(use, Step);
        Assert.Equal(WeaponPhase.Reloading, pad.Weapons.Phase);

        GameSim mouse = Shot(pad: false);
        mouse.Step(use, Step);
        mouse.Step(use, Step);
        Assert.Equal(WeaponPhase.Ready, mouse.Weapons.Phase);

        // With something to use in reach, Use uses it and the gun is left alone.
        Level withButton = Hall(b => b.Button("b", "hall", new N.Vector3(30f, 1.3f, 0.03f), ButtonAction.Heal, "button_heal"));
        GameSim atButton = new(withButton, new N.Vector3(30f, 0f, 0.9f), 0f) { UseAlsoReloads = true };
        Run(atButton, 0.6f);
        atButton.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Run(atButton, 0.4f);
        atButton.Step(use, Step);
        atButton.Step(use, Step);
        Assert.Contains(atButton.Events, e => e.Kind == SimEventKind.ButtonPressed);
        Assert.Equal(WeaponPhase.Ready, atButton.Weapons.Phase);
    }

    [Fact]
    public void ARoughAimWithAutoAim_ClearsARoom_ThatTheSameAimWithoutItDoesNot()
    {
        // Three men standing about, none looking. The "stick" turns to within a few degrees of each, never
        // closer, and fires from the hip: what a thumb does.
        static int Downed(float autoAim)
        {
            N.Vector3[] stand = [new(10f, 0f, 3f), new(8f, 0f, 5.5f), new(11f, 0f, 8f)];
            Level level = Hall(b =>
            {
                for (int i = 0; i < stand.Length; i++)
                {
                    b.Guard("g" + i, "hall", stand[i], 90f, new GuardDef(GuardKind.Soldier, [], Dummy: true));
                }
            });
            GameSim sim = new(level, new N.Vector3(20f, 0f, 5f), MathF.PI / 2f, guardTuning: Quiet) { AutoAim = autoAim };
            sim.Step(PlayerCommand.Idle with { SelectWeapon = 3 }, Step);
            Run(sim, 1.2f);

            float[] offBy = [3.5f, -3f, 4f];
            for (int target = 0; target < stand.Length; target++)
            {
                N.Vector3 to = stand[target] - sim.Player.Position;
                float wanted = MathF.Atan2(-to.X, -to.Z) + offBy[target] * MathF.PI / 180f;
                float turn = MathF.IEEERemainder(wanted - sim.Player.Yaw, MathF.Tau);
                sim.Step(new PlayerCommand(N.Vector2.Zero, turn, 0f, CommandButtons.None), Step);

                // Tap, tap, tap: three short bursts with a breath between.
                for (int burst = 0; burst < 3; burst++)
                {
                    Run(sim, 0.4f, PlayerCommand.Idle with { Buttons = CommandButtons.Fire });
                    Run(sim, 0.5f);
                }
            }

            return sim.Figures.States.Count(figure => figure.IsDown);
        }

        Assert.Equal(3, Downed(autoAim: 1f));
        Assert.True(Downed(autoAim: 0f) < 3, "without help the same thumb should miss someone");
    }

    [Fact]
    public void ThePadShakes_ALittleForAPistol_HardForTheShotgunAndAHit_AndItDiesAway()
    {
        Assert.Equal(0.25f, Rumble.ShotShare(0f));
        Assert.True(Rumble.ShotShare(Arsenal.Wren9.KickDegrees) < 0.6f);
        Assert.Equal(1f, Rumble.ShotShare(Arsenal.Harrow12.KickDegrees));

        Assert.Equal(1f, Rumble.BlastShare(2f, 5f));
        Assert.Equal(0f, Rumble.BlastShare(20f, 5f));
        Assert.InRange(Rumble.BlastShare(12.5f, 5f), 0.45f, 0.55f);

        GameSim sim = new(Hall(_ => { }), new N.Vector3(20f, 0f, 5f), 0f);
        Run(sim, 0.6f);
        sim.Events.Clear();
        Rumble rumble = new();
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        rumble.ApplyEvents(sim);
        Assert.InRange(rumble.High, 0.2f, 0.5f);
        Assert.Equal(0f, rumble.Low);

        sim.Events.Clear();
        sim.Explode(sim.Player.Position + new N.Vector3(4f, 1f, 0f), 6f, 20f);
        rumble.ApplyEvents(sim);
        Assert.True(rumble.Low >= Rumble.HurtStrength);

        for (int i = 0; i < 90; i++)
        {
            rumble.Update(1f / 60f);
        }

        Assert.Equal(0f, rumble.Low);
        Assert.Equal(0f, rumble.High);
    }

    [Fact]
    public void Bindings_SurviveATripThroughJson()
    {
        InputBindings defaults = InputBindings.CreateDefault();

        string json = defaults.ToJson();
        InputBindings back = InputBindings.FromJson(json, out IReadOnlyList<string> problems);

        Assert.Empty(problems);
        Assert.Equal(json, back.ToJson());
        Assert.Contains("\"Fire\"", json);
        Assert.Contains("\"RightTrigger\"", json);
        Assert.Equal([Keys.E], back.Keys[CommandButtons.Use]);
        Assert.Equal([MouseButton.Left], back.MouseButtons[CommandButtons.Fire]);
        Assert.Equal([Buttons.X], back.PadButtons[CommandButtons.Use]);
    }

    [Fact]
    public void ABindingsFile_MayChangeOneThing_MisspellAnother_OrBeRubbish_AndTheGameStillStarts()
    {
        InputBindings changed = InputBindings.FromJson(
            """{ "keys": { "Reload": ["T"], "Jump": ["Spacebar"], "Fly": ["F"] }, "pad": { "Jump": ["B"] } }""",
            out IReadOnlyList<string> problems);

        Assert.Equal([Keys.T], changed.Keys[CommandButtons.Reload]);
        Assert.Equal([Buttons.B], changed.PadButtons[CommandButtons.Jump]);

        // What the file didn't mention keeps its default; what it got wrong is reported, not fatal.
        Assert.Equal([Keys.E], changed.Keys[CommandButtons.Use]);
        Assert.Empty(changed.Keys[CommandButtons.Jump]);
        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, p => p.Contains("Spacebar"));
        Assert.Contains(problems, p => p.Contains("Fly"));

        InputBindings rubbish = InputBindings.FromJson("not json at all", out IReadOnlyList<string> why);
        Assert.Single(why);
        Assert.Equal(InputBindings.CreateDefault().ToJson(), rubbish.ToJson());
    }

    [Fact]
    public void ABindingsFileFromBeforeSpecial_StillLoads_WithSpecialAtItsDefault()
    {
        // 1.0.0's file lists every button there was, and Special wasn't one (R40).
        InputBindings defaults = InputBindings.CreateDefault();
        System.Text.Json.Nodes.JsonNode old = System.Text.Json.Nodes.JsonNode.Parse(defaults.ToJson())!;
        foreach (KeyValuePair<string, System.Text.Json.Nodes.JsonNode?> part in old.AsObject())
        {
            (part.Value as System.Text.Json.Nodes.JsonObject)?.Remove("Special");
        }

        old["keys"]!["Reload"] = new System.Text.Json.Nodes.JsonArray("T");
        Assert.DoesNotContain("Special", old.ToJsonString());

        InputBindings loaded = InputBindings.FromJson(old.ToJsonString(), out IReadOnlyList<string> problems);

        Assert.Empty(problems);
        Assert.Equal([Keys.T], loaded.Keys[CommandButtons.Reload]);
        Assert.Equal([Keys.V], loaded.Keys[CommandButtons.Special]);
        Assert.Equal([Buttons.DPadUp], loaded.PadButtons[CommandButtons.Special]);

        // Nothing else was on either by default.
        Assert.Single(defaults.Keys, pair => pair.Value.Contains(Keys.V));
        Assert.Single(defaults.PadButtons, pair => pair.Value.Contains(Buttons.DPadUp));
    }

    [Fact]
    public void TheBindingsFile_IsWrittenWithTheDefaults_IfThereIsNone_AndReadBackNextTime()
    {
        string folder = Path.Combine(Path.GetTempPath(), "silversight-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "bindings.json");
        try
        {
            InputBindings first = InputBindings.LoadOrCreate(path, out IReadOnlyList<string> problems);
            Assert.Empty(problems);
            Assert.True(File.Exists(path));

            File.WriteAllText(path, first.ToJson().Replace("\"R\"", "\"T\""));
            InputBindings second = InputBindings.LoadOrCreate(path, out _);
            Assert.Equal([Keys.T], second.Keys[CommandButtons.Reload]);

            // A folder that isn't there: the defaults, and a line saying why.
            InputBindings nowhere = InputBindings.LoadOrCreate(Path.Combine(folder, "missing", "bindings.json"), out IReadOnlyList<string> why);
            Assert.Single(why);
            Assert.Equal([Keys.R], nowhere.Keys[CommandButtons.Reload]);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
