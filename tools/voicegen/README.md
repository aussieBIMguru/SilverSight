# Spoken lines

Every line a guard can say, and every radio line, has a clip in `assets/voices`. The game plays the clip if it is there and the old wordless murmur if it is not. A test fails if a line is added without its clip.

**The clips there, 1,056 of them, were made between 23 Dec 2026 and 1 Jan 2027** with Piper and three public-domain voice models, on Gavin's word (D-128, D-129). Who made what, and under which licence, is in `THIRD-PARTY-NOTICES.md` at the top of the repository: keep it current.

## Making them

1. Get Piper's Windows build (`piper_windows_amd64.zip`, https://github.com/rhasspy/piper/releases, version 2023.11.14-2) and unzip it.
2. Beside the unzipped `piper` folder, make a `voices` folder holding, for each of `john`, `norman`, `bryce` and `kristin` (the women's voices, added 24 Dec 2026), the files `en_US-<name>-medium.onnx` and `.onnx.json` from https://huggingface.co/rhasspy/piper-voices (under `en/en_US/<name>/medium`).
3. Build, then run once:

```powershell
.\dev.ps1 build
src\SilverSight\bin\Debug\net10.0-windows\SilverSight.exe --make-voices "<dir>\piper\piper.exe"
```

That says each line in `Voices.AllLines()`, trims it, rolls off the lows and highs, brings it to a set loudness, and writes `assets/voices/say_<voice>_<words>.wav` at 11025 Hz. A clip that is there already is kept, so delete one to have it said again.

Piper sometimes babbles on for seconds after a line of a word or two. Each line is tried up to twelve times, more evenly after the third, until a take is about as long as its words (`Voices.LongestSeconds`). A clip that is too long is tried again on every run, and a test fails for it.

## Changing how they sound

- **Who speaks:** `Voices.CastOf`: a model, a pace and a pitch for each of the guards' four voices, the radio, and the three women's voices ("w" any woman, "m" Marsh, "e" the Chief). Four speakers make the eight voices; another model is another row. `Voices.OfFigure` says who gets which.
- **How it is treated and how loud:** `Voices.Treat`, `TalkLevel`, `ShoutLevel`, `RadioLevel`.
- **A new line:** add it to `GuardLines` and run the command again.

## Rules for a voice model

Gavin's rule (23 Dec 2026): MIT or freer, and acknowledged. Read the model's `MODEL_CARD` before using it; many Piper voices are non-commercial or share-alike and must not be used. Newer models (for example `en_US-joe`) do not load in this version of Piper.

eSpeak NG alone was tried first and dropped: too loud as first made, and robotic whatever was done to it.