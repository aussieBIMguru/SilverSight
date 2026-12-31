# Third-party notices

SilverSight's own code, levels, art, sounds and music are original and under the [PolyForm Noncommercial License 1.0.0](LICENSE) (MIT up to version 1.0.0). That licence covers none of what is listed here, which keeps its own. This file lists what it uses that somebody else made. The full licence texts are in [`licenses/`](licenses), here and in the installed game.

## In the game

| What | By | Licence |
|---|---|---|
| MonoGame 3.8.6.1 | MonoGame Foundation, Inc; portions by the Mono.Xna Team | [Ms-PL, and MIT for the Mono.Xna portions](licenses/MonoGame.txt) |
| StbImageSharp and StbImageWriteSharp, inside MonoGame | StbSharp contributors, after Sean Barrett's stb | Public domain or MIT |
| SharpDX 4.2.0, used by MonoGame | Alexandre Mutel | [MIT](licenses/SharpDX.txt) |
| .NET runtime and Windows Desktop runtime (in the installer's build only) | .NET Foundation and contributors; Microsoft | MIT. Their licences and notices are added to the installed game's `licenses` folder when a release is made |

The game's own lettering is drawn in code and uses no font file.

## Voice clips (`assets/voices`)

The spoken lines were written for SilverSight and turned into speech offline with the tools below. Only the resulting clips are in the repository; neither the program nor the voice models are shipped.

| What | By | Licence | Notes |
|---|---|---|---|
| Piper 2023.11.14-2, the speech program | Michael Hansen and contributors, https://github.com/rhasspy/piper | MIT | Run by hand to make the clips. Its download bundles eSpeak NG (GPL-3.0) to turn text into phonemes and ONNX Runtime (MIT); both are part of the tool, not of the game. |
| Voice model `en_US-kristin-medium` | Bryce Beattie, https://brycebeattie.com/files/tts/ | Model card: public domain (LibriVox recordings) | The women's voices. Trained from scratch. |
| Voice model `en_US-john-medium` | Bryce Beattie | Model card: public domain (LibriVox recordings) | Men's voices. Fine-tuned from `kristin`. |
| Voice model `en_US-norman-medium` | Bryce Beattie | Model card: public domain (LibriVox recordings) | Men's voices. Trained from scratch. |
| Voice model `en_US-bryce-medium` | Bryce Beattie, his own voice | Model card: public domain | Men's voices and the radio. Fine-tuned from an unreleased voice of his. |

The models came from the `piper-voices` collection, https://huggingface.co/rhasspy/piper-voices. All four model cards were read again on 26 Dec 2026. Their author adds: "Feel free to use these for any legal and ethical purpose."

Voices looked at and **not** used because their data is not freely licensed: `en_GB-alan`, `en_US-ryan` and `en_US-hfc_male` (non-commercial), and `en_GB-northern_english_male` (share-alike).

## Used to build and test, not shipped

| What | Licence |
|---|---|
| MonoGame Content Builder 3.8.6.1 (compiles the shader) | Ms-PL |
| xUnit 2.9.2 and xunit.runner.visualstudio 2.8.2 | Apache-2.0 |
| Microsoft.NET.Test.Sdk 17.12.0; Newtonsoft.Json 13.0.1, which it uses | MIT |
| Inno Setup 6, https://jrsoftware.org (makes the installer) | Inno Setup License |

## Inspirations and trademarks

SilverSight is a homage, and its closing credits and README name what it is a homage to. With thanks to:

| What | Credit |
|---|---|
| *GoldenEye 007* (1997) and *Perfect Dark* (2000) | Made by Rare |
| Nintendo 64 | Nintendo |
| James Bond, and the name GoldenEye | Ian Fleming, who created Bond and named his home in Jamaica Goldeneye |

**SilverSight is not affiliated with, endorsed by or connected to** Rare, Nintendo, Microsoft, the Ian Fleming estate, the owners of the James Bond films and trademarks, or anyone else named here. All names and trademarks belong to their owners and are used only to acknowledge an influence. Nothing of theirs is in the game: no code, art, sound, music, levels, characters or story.

## Fiction and likenesses

SilverSight is a work of fiction. Its characters, agencies and events are invented, and any resemblance to real people, living or dead, or to real organisations is coincidental and not intended. Real places are used fictitiously. The voices are computer-generated and aren't meant to imitate anyone.

## The SilverSight name

SilverSight's licences cover copyright only. They give no right to use the SilverSight name or logo in a way that suggests a fork, or another game, is official or endorsed.

## Earlier work

Some pure code (the sound synthesiser's oscillator and envelope, among others) was copied from PolyGunner, Gavin Nicholls's own earlier project.
