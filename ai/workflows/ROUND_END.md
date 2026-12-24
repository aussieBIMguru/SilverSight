# Close a round

1. Run `dotnet build` and `dotnet test`. Fix warnings and failures first. If something can't be fixed, say so plainly in the handover.
2. Go through the round's "Done when" list. Tick only what you have checked in this session.
3. Review the round's diff for leftover `TODO(R<n>)` markers, oversized files, unnamed numbers, missing tests and third-party names.
4. Update the documents:
   - **Round file:** Result section, phase statuses, overall status (Play-test, or Closed if Gavin has already played it).
   - **HANDOVER:** rewrite for the new state. Remove anything out of date. Be honest under "Not seen on screen".
   - **DECISIONS:** any call made and not yet logged.
   - **BACKLOG:** add what was left out; delete what was finished.
   - **BRIEF:** only if the design changed.
5. Commit locally on `develop`. Don't push.
6. Tell Gavin, briefly: what he can do now, how to launch it, the three to five things most worth checking by feel, and what comes next.
