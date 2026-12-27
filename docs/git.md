# Git

> Bootstrap 2026-12-12'de gözden geçirildi: güvenli varsayılanlar korundu; trivial politikası, commit scope'ları ve PR kuralları eklendi.

## Branching
- `feature/<spec-no>-<short-name>` — **no branch without a spec.** Also for CHANGE-lane mini-specs.
- Refactors: `refactor/<spec-no>-<short-name>` (mini-spec with Changed behavior = none).
- Fixes: `fix/<report-id>-<short-name>` (bug fixes carry a report, not a spec number);
  incidents: `incident/<date>-<short-name>`; trivial changes: `trivial/<short-name>` (see below).
- Bootstrap: `chore/bootstrap` — the bootstrap output (`workflows/bootstrap.md`), merged like
  any branch.

## Commits
- Conventional Commits, with a plan reference: `feat(catalog): paging endpoint [plan 0001/3]`.
  Review fixes name their fix round instead of the step:
  `fix(catalog): empty page size [plan 0001/fix-2]` — the reviewer counts rounds from these
  (R-06 after round 3).
- Agent commits follow the same standard: the agent writes the message, the human approves it
  through the gate before the commit, not one by one — an approved plan covers its
  `[plan NNNN/n]` and `[plan NNNN/fix-k]` commits, the ship approval the ship commit. Every
  message stays visible in the branch and the PR. Lite and strict alike.
- Only `./scripts/check`'s own exit code gates a commit or a push. Never pipe its output into
  another command in the chain that decides it: in `./scripts/check | grep … && git commit` the
  chain takes grep's exit code, so a red check commits. Keep the output aside and gate on check
  alone: `./scripts/check > check.log 2>&1 && git commit …` (then show `check.log`).
- Commit named paths only: `git commit -- <paths>`, never `git add -A`, `git add .` or
  `commit -a`. Another session or tool may have written or staged files in the same tree.

## Spec and ADR numbers
- A new spec or ADR number comes from `./scripts/number spec|adr`, never from "the highest + 1"
  on your branch: two people branching from the same `main` would both take it. The script
  reserves the number as the tag `spec/NNNN` or `adr/NNNN` on the shared remote (any git host);
  the server refuses a tag that exists, so a number is given out once.
- The tags are reservations: never deleted (an abandoned number stays a gap), never moved, never
  pushed with `--tags`. CI does not run for them: `.github/workflows/check.yml` ignores `spec/**`
  and `adr/**`; on another host, exclude those tags from the pipeline the same way.
- Offline, `--offline` takes a local number without reserving it. doctor's number check (CI,
  against the pull request's target) catches a collision; it sees the target as it was when CI
  last ran, so require branches to be up to date before merge where the host offers it. On GitHub
  the target is `origin/$GITHUB_BASE_REF`; on another host set `ANEW_TARGET_REF` to the target
  branch's tip (e.g. `origin/main`) for `./scripts/doctor --strict`.

## Paralel çalışma (git worktree)
İnsan başka türlü istemedikçe aynı anda **en çok iki iş** yürür. Her işin kendi branch'i, kendi klasörü
(worktree) ve kendi ajan oturumu vardır; iki iş aynı klasörü paylaşmaz, bir klasörde branch değiştirilerek
ikinci işe geçilmez. Kapılar (spec, plan, triage, ship) her işte ayrı ayrı geçerlidir.

- **Klasör:** birinci iş ana klasörde kalabilir; ikincisi reponun **yanında**
  `../company-scorecard-worktrees/<short-name>` altında açılır. Repo içine worktree açılmaz: iç
  klasör ana klasörde izlenmeyen dosya olarak görünür, arama araçları ve `doctor` onu da tarar.
- **Açma** (ana klasörden; branch adı yukarıdaki Branching kuralına uyar, spec numarası `./scripts/number`'dan gelir):
  ```sh
  git fetch origin
  git worktree add --no-track -b <branch> ../company-scorecard-worktrees/<short-name> origin/main
  ```
  Ajan oturumu yeni klasörde başlatılır. Orada yalnız git'teki dosyalar vardır: `npm ci --prefix web`
  yeniden çalışır; `.env.local` gerekiyorsa insan oluşturur.
- **Birlikte yürüyebilir mi?** İkinci işe başlamadan önce ve planı yazılınca iki planın "Files to change or
  add" listeleri karşılaştırılır. Aynı DbContext'e migration ekleyen, aynı hassas alanın kodunu değiştiren ya
  da biri ötekinin sonucuna dayanan işler sıraya konur. Küçük ortak dosyalar (`Program.cs`, `texts.ts`)
  engel değildir; planın Risks bölümüne yazılır.
- **Ortak kalanlar:** worktree klasörü ayırır, makineyi ayırmaz.
  - 5432, 5081 ve 5173 portları ile `dotnet user-secrets` ortaktır: uygulama aynı anda **tek** worktree'de
    çalıştırılır. Yoksa ikinci önyüz başka porta geçip öteki işin API'sine bağlanabilir; API de Development'ta
    açılırken kendi migration'larını bağlandığı veritabanına uygular.
  - Yerel veritabanı yalnız ana klasörden `docker compose` ile açılır: başka klasörden açılırsa Compose ayrı ve
    boş bir veritabanı kurar. Migration'lı bir iş çalıştırıldıysa şeması orada kalır; öteki işin uygulaması
    çalıştırılmadan önce veritabanının sıfırlanıp sıfırlanmayacağı insana sorulur.
  - `./scripts/check` her worktree'de ayrı çalışır; integration testleri kendi konteynerini açar. Full check
    ve `./scripts/residue` iki işte aynı anda değil, sırayla çalıştırılır.
  - `git stash` bütün worktree'lerde ortaktır: kullanılmaz, yarım iş kendi branch'ine commit edilir.
- **Backlog numarası (`B-<n>`)** rezerve edilmez: iki iş aynı numarayı alabilir. İkinci birleşen, `main`'i
  aldıktan sonra kendi eklediği maddeyi ve ona verilen referansları yeniden numaralar.
- **Birleştirme sırayla:** ilk iş birleşince öteki `git fetch origin && git merge origin/main` ile güncellenir
  (rebase yok; çakışan dosyalar adıyla `git add` edilir, merge yolsuz `git commit` ile biter), full check yeniden yeşil olur, sonra ship'e gider. Çakışma çözümü kod değiştirdiyse o diff
  yeniden bağımsız incelenir.
- **Kapatma:** PR birleşince önce o klasördeki oturum, terminal ve sunucular kapatılır (Windows açık klasörü
  sildirmez) ve git'in yok saydığı dosyalara (`.env.local`, loglar) bakılır: komut onları sormadan siler. Sonra
  ana klasörden `git worktree remove ../company-scorecard-worktrees/<short-name>`.
  Komut commit edilmemiş iş yüzünden reddederse `--force` kullanılmaz; önce insana sorulur. Klasör elle
  silinmez; yalnız git kaydı kalkmış ama klasör kalmışsa onu insan siler. Açık işler: `git worktree list`.

## Forbidden
- Direct commits to the default branch.
- Force push, history rewriting on shared branches. Undo = `git revert` (see recovery R-11).

## Trivial changes
<!-- Set at bootstrap. Applies only to requests the change-request triage rubric
     (workflows/change-request.md) classifies as TRIVIAL: no acceptance criterion changes, no shared code. -->
- Policy: **(1) PR + one reviewer, no spec** — bootstrap 2026-12-12'de seçildi. (Alternatifler
  seçilmedi: (2) `trivial/<short-name>` branch'inde doğrudan commit · (3) her şey mini-spec'ten geçer.)
- Always: one narrow commit, `scripts/check` green. A second file or a new test means re-triage.
- Hassas alana (`docs/domain.md`) dokunan bir değişiklik hiçbir zaman trivial değildir.

## Commit scopes
Conventional Commits scope'u modül adlarıyla sınırlıdır: `identity`, `customers`, `pipeline`,
`jobs`, `expenses`, `targets`, `scorecard`, `import`, `audit`, `digest`, `web` (önyüz), `infra`, `docs`.

## Pull requests
- PR template checklist completed; `scripts/check` green in CI; squash-merge.
- Hassas alana dokunan PR açıklamasında `Sensitive area: <ad>` satırı yer alır; insan incelemesi şarttır.
- `main` branch koruması (GitHub ayarı, insan açar): CI `check` zorunlu, branch güncel olmalı,
  bir onay zorunlu, force push kapalı.
