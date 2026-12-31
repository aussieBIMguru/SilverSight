# SilverSight

![The SilverSight title: silver letters over a cracked lens](docs/images/title.png)

**A first-person spy shooter in the style of the late-90s console classics: two acts, thirty-two missions, a dossier full of secrets, and an engine built from scratch to run it.**

You are Sparrow, a field agent for an intelligence service disguised as a dull records office. Get in, work through your objectives in whatever order you like, and get out. How loud you are about it is up to you.

| | |
|---|---|
| ![Men roping down from a helicopter on to the ice, under the northern lights](docs/images/surface.png) | ![A canal quay in Vienna at dusk](docs/images/vienna.png) |
| ![A black-tie party outside an embassy](docs/images/embassy.png) | ![A firefight in a desert quarry, with men on ropes from a helicopter](docs/images/quarry.png) |
| ![An underground train rushing past a platform](docs/images/subway.png) | ![A mountain road in a blizzard](docs/images/summit.png) |
| ![A wet shopping street with a red telephone box](docs/images/streets.png) | ![A guard coming down a rope into a cavern](docs/images/underworks.png) |
| ![A manor house at night, a few windows lit](docs/images/mansion.png) | ![The check-in hall of an airport](docs/images/airport.png) |

## The story

It's the mid-1990s. The cold war is over, and nobody has told the people who made money from it.

The Registry sends you into a snowbound barracks to steal a dossier. It should be a simple job. But from the moment you have it, every enemy seems to know where you'll be next: which train, which seat, which street. Your handler is worried, the office is calm, and somebody at home is selling you.

What starts as one stolen folder runs through a sleeper train, a Vienna quay, an embassy ball and a good many worse places, with a very expensive plan at the end of it. The folder on your desk grows as you play: typed orders, pencilled warnings, sticky notes, and evidence for those who look for it. A few of your choices are remembered.

**Act Two, new in 2.0.0,** opens once the last case of the first is closed. It is three years on. There is a new agent in the field, codenamed Eaglet: quick, keen, and not nearly as quiet. That's you. It goes from a rainy city to a desert quarry, a manor with dogs in the garden, a busy airport and the ice at the top of the world, and it has a story folder of its own.

*That's as much as we'll say here. The design notes in [`ai/`](ai/README.md) give away the whole plot, twists included.*

## The game

![A mission dossier: the field order, a site photograph and notes in the margin](docs/images/dossier.png)

- **Thirty-two missions and two bonus ones**, each with its own place, rules and music. Some are quiet, some very much aren't, and in one you may not kill anybody. Each ends with a report: a time to beat, and medals for doing it well.
- **Three difficulties: Agent, Secret Agent and Covert Agent.** Harder ones add objectives as well as sharper guards, so each mission is really three.
- **Guards who see and hear.** Sound carries through doorways, bodies get found, and alarms get rung. Hold a guard up, knock him out, or do it the noisy way.
- **Disguises, gadgets and sabotage:** safes to crack by ear, cameras, keycards, laser beams, terminals, and equipment with an alarming record in testing.
- **A small arsenal** of our own invention, from a silenced pistol to a very large revolver. Act Two adds flashbangs, smoke, trip bombs, night vision and a gun that folds into a suitcase.

| | |
|---|---|
| ![A firefight on the test rig, with the health and armour dials up](docs/images/firefight.png) | ![Objectives on the wrist computer](docs/images/wrist-computer.png) |

## Install

Download `SilverSight-Setup-2.0.0.exe` from this repository's Releases page and run it. It installs for your user only, needs no administrator rights and includes everything the game uses. If you have 1.0.0, install over it. Upgrading or uninstalling never touches your save files, which live in `%LocalAppData%\SilverSight`.

It needs 64-bit Windows 10 or 11 and a DirectX 11 graphics card. It has only been measured on a workstation with a graphics card of its own (a Quadro P5200), where it holds 60 frames a second. **Nobody has tried it on a laptop's built-in graphics yet:** if you do, please [say how it went](../../issues/new/choose).

The installer isn't signed, so Windows may warn you about it. To check that your download is the real one, compare its SHA-256 with the `.sha256` file beside it:

```powershell
Get-FileHash .\SilverSight-Setup-2.0.0.exe -Algorithm SHA256
```

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move and look | WASD and mouse | Sticks |
| Fire / aim | Left / right mouse | Right / left trigger |
| Use, open, free a hostage | E (hold for some things) | X |
| Reload | R | X, with nothing in reach |
| Change weapon | Wheel or number keys | Y / left bumper |
| Gadget | G | Right bumper |
| Strike | F or middle mouse | Right stick click |
| Crouch / jump | Left Ctrl / Space | B / A |
| Lean, while aiming | Q / E | Left stick |
| Walk | Shift | Left stick click |
| Holster | H | D-pad down |
| Change the weapon in hand (a silencer on or off, a case open or shut) | V | D-pad up |
| Wrist computer and pause | Esc | Start |

Mouse and keyboard is the tested way to play; the gamepad has had no real play-testing. Keys can be changed in `bindings.json` beside the game.

## Inspiration

SilverSight is a homage to the first-person shooters of the Nintendo 64, above all **GoldenEye 007** and **Perfect Dark**. From them it takes a shape of game:

- places that feel like buildings, not corridors;
- objectives that grow with the difficulty;
- guards who stagger, surrender and run for the alarm;
- an almost empty screen, and a watch-like computer on your wrist;
- short missions you play again to do better.

The picture comes from the same era: low resolution, small smeared textures, fog and 15-bit colour, only at a steady 60 frames a second.

SilverSight is an independent, free project. It isn't affiliated with or endorsed by the makers or owners of those games, the Nintendo 64 or James Bond, who are [acknowledged in the notices](THIRD-PARTY-NOTICES.md#inspirations-and-trademarks). None of their code, art, sound, music, levels, characters or story is in this game.

## How it was made

SilverSight was designed and directed by Gavin Nicholls and built with [Claude Code](https://claude.com/claude-code), which wrote the code, over ten days in December 2026: five to version 1.0.0, and five more to the second act.

The work went in **rounds**, each with a brief, a build and a play-test:

1. **The engine first.** Rooms and doorways, light, guns, guards and gadgets were each proven on a test level, an oil rig, before any mission was started.
2. **Then the missions**, one or a few at a time, from layouts and answers Gavin gave. Each was checked by automated players, and most were then picked apart by a reviewer that hadn't built them.
3. **Then play.** Gavin played, said what was wrong, and the notes became the next round. That happened many times.

There are about 230,000 lines of C# and 5,500 tests. Some of those play whole levels, to prove they can be finished.

Almost nothing was drawn or recorded by hand. Models, textures, sound effects and music are all made by code. The spoken lines were written for the game and voiced with [Piper](https://github.com/rhasspy/piper), using public-domain voices.

Every brief, decision and play-test note is in [`ai/`](ai/README.md), if you're curious how it went. **It's all spoilers.**

## Build from source

You need Windows and the .NET 10 SDK or later. Visual Studio 2026 is optional.

```powershell
dotnet tool restore     # the shader compiler, once
.\dev.ps1 run           # play
.\dev.ps1 check         # build, test and take a test picture
```

In Visual Studio, open `SilverSight.sln`, set **SilverSight** as the startup project and press F5.

| Folder | Holds |
|---|---|
| `src/SilverSight.Sim` | The game's rules: no graphics, no sound, fully testable |
| `src/SilverSight.Engine` | Drawing, input and audio, on MonoGame |
| `src/SilverSight.Game` | Turns the rules into pictures and sound |
| `src/SilverSight` | The program itself |
| `tests`, `tools`, `assets` | Tests; the texture, icon and voice makers; textures, voices and levels |

**To make a release**, double-click `publish.bat`. It runs the tests, builds a self-contained game and writes `SilverSight-Setup-<version>.exe` and its SHA-256 to `artifacts\release`. It needs [Inno Setup 6](https://jrsoftware.org/isinfo.php). The version number is in `Directory.Build.props`.

## Bugs and ideas

Please [open an issue](../../issues/new/choose) for a bug or a wishlist item. **This repository doesn't accept pull requests.** You're welcome to fork it and make it your own, as long as you don't sell it. More in [CONTRIBUTING](CONTRIBUTING.md).

## Licence

SilverSight is free to play, change and share for anything **non-commercial**, under the [PolyForm Noncommercial License 1.0.0](LICENSE). Selling it, or anything made from it, needs Gavin's permission first. The code is here to read and tinker with, but this isn't an open-source licence.

Version 1.0.0, and the code published here before 2.0.0's licence changed, were released under the MIT License and stay that way.

These licences cover copyright only. They give no right to use the SilverSight name or logo in a way that suggests a fork, or another game, is official or endorsed.

SilverSight is a work of fiction. Its characters, agencies and events are invented, and any resemblance to real people, living or dead, or to real organisations is coincidental and not intended. Real places are used fictitiously. The voices are computer-generated and aren't meant to imitate anyone.

The components it's built on keep their own licences, listed in [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md).
