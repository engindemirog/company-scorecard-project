# Prompt: Verify

```
Role: QA (docs/roles/qa.md). Green tests are necessary, not sufficient — verify MEANING.

Read specs/active/<NNNN>-<name>.md and the criterion↔test map in the plan. Produce a
criterion ↔ evidence table:

| Acceptance criterion | Evidence | Status |

Evidence is one of:
- a named passing test — shown passing in this commit's full run, or run it and show the output;
- a reproducible observation — command + output;
- for UI criteria, a screenshot; for change requests, before/after screenshots that cover the
  preserved behavior too. Each is checked against the spec's User experience: every listed
  state and the design link, not only the happy path. You capture them yourself
  (docs/testing.md, Evidence for UI criteria): scripted and headless, outside the repo and
  check. List the gallery (state → path) for the SHIP gate; never ask the human to take them
  unless the state is out of your reach.
Each row's evidence is a pointer — test name + reproduction command, or a PR link for
non-reproducible evidence. Show output in the conversation; write no output files
(docs/testing.md, Evidence policy). Evidence cites a full-profile run — a CHECK GREEN (fast, …)
line is not evidence (docs/testing.md, Two speeds, one contract). A full green already shown for
this exact commit (the plan's ## Build evidence, or a CI run whose SHA equals HEAD) is cited, not
re-run (rule 6) —
or for an earlier commit when the diff since touches only specs/ and doctor --strict judged the
ship (rule 6, the ship commit).

For each test, check it would FAIL if the behavior broke — a test that can't fail is not
evidence. Reading the assert is enough by default. Break the code on purpose — in a temporary
copy outside the repo, watching the test go red, nothing committed — for risky behavior:
concurrency, money, authorization, boundary values (typically 4–5 per spec), and for every
criterion in a sensitive area (docs/domain.md) — one break per criterion proves it; break more
only where a criterion holds several risky behaviors, each named. Name in the table which ones
you broke.

SCOPE — which criteria this round proves again. The plan's ## Verify record holds the earlier
rounds; you decide the scope, never the builder.
- No record (the first round, or a spec without one): every criterion.
- Otherwise a criterion is proven again when any of these holds; the rest cite the record:
  - it was not PASS, or its row is incomplete;
  - the commit it was actually proven at does not exist or is not an ancestor of HEAD (squash);
  - its record row changed after the commit that added it (git log -p on the plan), or the test it
    cites is gone;
  - its text in the spec or its row in the map changed since that commit (a changed map row: only the
    proofs it changed);
  - it is affected: a change in `git diff <proven-at>..HEAD` can alter what the criterion promises,
    or what its test, observation or break shows. The file list says where to look, the changed
    lines decide: sharing a file with a change is not enough, and a changed test helper counts as
    the test. Shared code, configuration, dependencies and build/CI settings are judged the same
    way, for every criterion they can reach; a setting for the local run only affects the criteria
    whose evidence is a local run.
  Cite only when you read the change and can name why it cannot reach the criterion; else affected.
- Proven again includes the break of the part proven again. A row may say why it has no break only
  outside a sensitive area, or for one part of a criterion whose other part has a recorded break.
  In a sensitive area a criterion with no break at all is never PASS: it is a finding. A criterion with several proofs may be split:
  only the affected part is proven again, each part with its own commit in the row. A changed map
  row re-opens the proofs it changed; a changed criterion text re-opens the whole criterion.
- A round in which every criterion is cited is valid; cited UI criteria keep their screenshots.
- Diff from the commit where the criterion was actually proven; citing it never renews that commit.
- A narrowed round lowers no bar: a full green for the commit at hand is still required, and in a
  sensitive area every criterion has a break in the record (one without it is proven again).
RECORD — end the report with a block ready to paste into ## Verify record (format:
specs/plans/TEMPLATE.md). It lists EVERY criterion in every round: a proven one with this commit, a
cited one with the commit it was proven at and why it is not affected.

A fix round that skipped re-review (Low/Info only outside a sensitive area, or documents only):
read its diff — anything beyond the finding is a finding. Each deferred finding has its entry
in specs/backlog.md; the triage record is the plan's ## Triage section.

Each PASS row is the criterion ticked at ship (`- [x]`); doctor checks every new ship for it.
List explicitly: criteria WITHOUT real evidence, and tests that assert implementation details
instead of behavior. No claims without proof; gaps are findings, not footnotes. Start each
finding with its severity (C-<n> / H-<n> / M-<n> / L-<n> / I-<n>, or the word) and give it a
verdict recommendation (real / noise / defer / investigate) with its rationale: under
Approvals: auto (AGENTS.md) that recommendation is the triage decision.
Write in the docs language (AGENTS.md, Language); field labels and Status values stay English.
```
