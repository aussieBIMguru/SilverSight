# Third-party notices

SilverSight's own code, levels, art, sounds and music are original. This file lists what it uses that somebody else made.

## Voice clips (`assets/voices`)

The spoken lines were written for SilverSight and turned into speech offline with the tools below. Only the resulting clips are in the repository; neither the program nor the voice models are shipped.

| What | By | Licence | Notes |
|---|---|---|---|
| Piper 2023.11.14-2, the speech program | Michael Hansen and contributors, https://github.com/rhasspy/piper | MIT | Run by hand to make the clips. Its download bundles eSpeak NG (GPL-3.0) to turn text into phonemes and ONNX Runtime (MIT); both are part of the tool, not of the game. |
| Voice model `en_US-john-medium` | Bryce Beattie, https://brycebeattie.com/files/tts/ | Model card: dataset public domain (LibriVox recordings) | Guards' voices "a" and, pitched up, "d". |
| Voice model `en_US-norman-medium` | Bryce Beattie | Model card: dataset public domain (LibriVox recordings) | Guards' voice "b". |
| Voice model `en_US-bryce-medium` | Bryce Beattie, his own voice | Model card: dataset public domain | Guards' voice "c" and, pitched down, the radio. |
| Voice model `en_US-kristin-medium` | Bryce Beattie, https://brycebeattie.com/files/tts/ | Model card: dataset public domain (LibriVox recordings) | The women's voices: "w" (any woman, guard or guest), "m" (Marsh) and, slowed and pitched down, "e" (the Chief). Its card was read on 24 Dec 2026. |
| The `piper-voices` collection the models were taken from | https://huggingface.co/rhasspy/piper-voices | MIT | Each model's own card governs its data; the three above were read on 23 Dec 2026. |

Voices that were looked at and **not** used because their data is not freely licensed: `en_GB-alan` (not for commercial use), `en_US-ryan` and `en_US-hfc_male` (non-commercial), `en_GB-northern_english_male` (share-alike). British voices under CC BY 4.0 (`en_GB-vctk`, `en_GB-aru`, `en_GB-alba`) were left out only because Gavin asked for MIT or freer; they would need nothing but this acknowledgement.

## Libraries

| What | Licence |
|---|---|
| MonoGame 3.8.6.1 (framework and content builder) | Ms-PL |
| ImGui.NET 1.91.6.1, and Dear ImGui which it wraps | MIT |
| xUnit 2.9.2, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk (tests only) | Apache-2.0 / MIT |

## Reference code

Some pure code (the sound synthesiser's oscillator and envelope, among others) was copied from PolyGunner, Gavin Nicholls's own earlier project.