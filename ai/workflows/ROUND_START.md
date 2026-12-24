# Start a round

0. **Look at what has changed in `ai/` first** (Gavin, 23 Dec 2026). He sometimes runs another Claude session alongside to grow the spec and the brief, so files appear and change that this session didn't write. List `ai/` by date, run `git status -- ai` and `git log -- ai`, and **read every file that is new or changed since you last read it, round files for later rounds included**: a round may already have a full spec with settled answers. Never write a round file for work that already has one. Never restore or overwrite a file in `ai/` without first looking at what is in it that isn't yours.
1. Read `ai/HANDOVER.md`, `ai/BACKLOG.md`, `ai/DECISIONS.md` and the milestones in `ai/BRIEF.md`.
2. **If a round is already building**, resume it: read its progress log, check `git status` and the last commits, run the build and tests, then continue from the first unfinished phase. Skip the rest of this list.
3. If the round file doesn't exist, copy `ai/rounds/_TEMPLATE.md` to `ai/rounds/R<n>_<NAME>.md` and fill it in from the milestone, plus any backlog items that belong with it.
4. Keep it small: 3 to 7 phases, each ending in something that runs. Put risky or unknown work first.
5. Ask Gavin only the questions that change what gets built, each with a recommended default. Ask whether the round is attended or unattended if he hasn't said.
6. Record the answers in the round file, and in DECISIONS if they outlast the round.
7. Check the build is green before changing anything. Set the status to Building in the round file and the handover, commit, then start the first phase.
