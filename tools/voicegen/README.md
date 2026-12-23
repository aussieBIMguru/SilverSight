# Spoken lines

Every line a guard can say, and every radio line, can have a clip in `assets/voices`. The game plays the clip if it is there and the old wordless murmur if it is not, so the game runs with none.

**There are no clips yet.** They need a speech program, and the only copy on this PC (23 Dec 2026) had lost its language files.

## Making them

1. Get [eSpeak NG](https://github.com/espeak-ng/espeak-ng/releases) and unpack it without installing: `msiexec /a espeak-ng.msi /qn TARGETDIR=<dir>`.
2. Build, then run once:

```powershell
.\dev.ps1 build
src\SilverSight\bin\Debug\net10.0-windows\SilverSight.exe --make-voices "<dir>\eSpeak NG\espeak-ng.exe"
```

That says each line in `Voices.AllLines()` (two guards' voices and the radio's), trims it, rolls off the lows and highs, drives it (harder for a shout; hard, with static, for the radio), and writes `assets/voices/say_<voice>_<words>.wav` at 11025 Hz.

To change how they sound: the speech program's voice, pitch and pace are in `Program.MakeVoices`; the treatment is `Voices.Treat`. Add a line to `GuardLines` and run it again.

## Licence

eSpeak NG is GPL-3.0. That covers the program, not what it says, so the clips can ship. The program is run by hand and is not part of the game or the repository. Gavin has not yet said yes to using it.