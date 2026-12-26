# R38: Release

*Started 26 Dec 2026 · Milestone M13 · Attended · Status: Built*

## Goal

The repository can be made public and the game handed to anyone: a README about the game, licences in order, and an installer.

## Settled questions

| Question | Answer | By |
|---|---|---|
| What is the README about? | The game, its inspiration, how it was made and the core of the story, with screenshots and no major spoilers | Gavin |
| Pull requests? | None. Issues for bugs and wishlist items | Gavin |
| How is it distributed? | `publish.bat`, an Inno Setup installer, a basic icon and a SHA-256, as PolyGunner has | Gavin |
| Do the notes in `ai/` stay? | Yes, behind a spoiler warning (D-212) | Claude, default |

## What was done

- **README** rewritten; ten pictures in `docs/images`, all stills from the game at three times their size. None shows a face, name or place that gives the plot away.
- **CONTRIBUTING** and two issue forms.
- **Licences checked at their sources.** The four voice models are public domain; two are fine-tuned, from another of the four and from the author's own unreleased voice. Added to the notices: SharpDX, cimgui, StbImageSharp, ProggyClean and the .NET runtime, which were shipped and not listed. Full texts are in `licenses/` and go out with the game.
- **A published build had no voices.** Only PNGs were copied beside the exe. Voices, levels, the licence and notices now go too, and `build/publish.ps1` fails if any are missing.
- **Icon, installer, publish script.** See the handover, "Making a release".
- **A card of thanks in the credits,** straight after the homage: Rare, Nintendo and Ian Fleming, and that the game isn't affiliated with any of them. The reel is two bars longer (2:00) and its music with it. Seen in stills; the new bars are **not heard by Claude**.
- **Notes tidied:** the handover rewritten from 229 lines of history to one current page, `ai/README.md` added, the brief marked as the starting plan, personal folder paths removed.

## Progress log

See "Result".

## Result

`SilverSight-Setup-1.0.0.exe` is 72 MB. Tried silently on Gavin's PC, into a folder outside the repository: it installs with all 577 voice clips; the installed game starts and draws, with its icon on the window; installing over it keeps the bindings and designed levels and clears old libraries; uninstalling leaves only the player's own level, and the save files were untouched.

**Not tried:** the installer's pages by hand; a PC without .NET or this repository; the published game played rather than started; the published voices listened to; `publish.bat` with its own test step (the tests were run separately, in Debug).

**Left for Gavin:** pushing, making the repository public, and putting the installer on the Releases page. What is still open for a release is in the backlog, "Before release".
