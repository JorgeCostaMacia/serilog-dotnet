# serilog-dotnet — working in this repo

Extensions for Serilog — a logging baseline as one `LoggerConfiguration` call: the log context, thread, process and exception-detail enrichers, plus the entry assembly's `Version` and `Application` — shipped on NuGet as `JorgeCostaMacia.Serilog`. An independent project, not affiliated with Serilog: the README says so, and the repo name must never read as Serilog itself.

## Features start with a plan

Every `feat` and every breaking change starts with an OpenSpec change (`/create-plan` or `/openspec-propose`): specs and a `plan.md`, which a person approves before any code. Each run of `/implement-plan-phase` or `/openspec-apply-change` implements one phase in its own pull request, and the last phase archives the change. Fixes, chores and dependency updates do not need a plan. OpenSpec's skills live on each machine, not in the repository: on a new machine, run `openspec init --tools claude --scope global` once, and `openspec update` after each CLI update.

## Layout

- `src/JorgeCostaMacia.Serilog/` — the package. `test/JorgeCostaMacia.Serilog.Tests/` — its tests, mirroring the package's folders (`Infrastructure/`); a real logger writes into `Serilog.Sinks.InMemory`, so nothing external is needed. `assets/` — icons + social preview.
- **3-tier `Directory.Build.props`**: **root** (repo identity — Authors / Company / Copyright / Repository — + the single `VersionPrefix`; TFMs `net10.0;net11.0`; ImplicitUsings, Nullable, AnalysisLevel, EnforceCodeStyleInBuild, TreatWarningsAsErrors, the NuGet audit; `IsPackable` false by default) → **`src/`** (`IsPackable` true, package-output: icon / readme / license, SourceLink, symbols, `GenerateDocumentationFile`, pack of LICENSE/COPYRIGHT/icon/README) → **`test/`** (test settings). The `src` csproj declares **only** `Description` / `PackageTags` and its package references; everything else is inherited from the props (don't restate it).

## Targets & stack

- TFMs: **`net10.0;net11.0`**, the .NET versions that Microsoft supports, built from the same source. **No per-TFM conditional** (`#if NET11_0_OR_GREATER`): add one only when an API of the newer runtime is worth it, and say why.
- Serilog: **4.x**, with the three packages the baseline needs — `Serilog.Enrichers.Thread`, `Serilog.Enrichers.Process` and `Serilog.Exceptions`. Nothing else: the sinks, and `Serilog.Settings.Configuration` for `ReadFrom.Configuration`, are the host's choice and stay with it, so this package never drags a sink into an app.
- Tests: **xUnit v4 (the `xunit.v3` package, 4.x) on Microsoft.Testing.Platform v2 (MTP)** — test projects are `OutputType=Exe`, `dotnet test` runs MTP because the root **`global.json`** opts in, and `xunit.runner.visualstudio` is referenced for IDE discovery, as `testing-dotnet` sets up. Running them needs the **.NET 11 SDK**, which builds both targets, and the **.NET 10 runtime** for the `net10.0` run.
- Source is **UTF-8 without BOM** (`.editorconfig` `charset = utf-8`). camelCase locals, PascalCase types, I-prefixed interfaces. Copyright year stays **2023** (deliberate — don't bump).
- **Explicit types everywhere — spell the type out.** Never `var`, never target-typed `new()`, never collection expressions `[]`: write `new Foo(...)`, `new byte[] { ... }`, `new List<T> { ... }`, `Array.Empty<T>()`. The `.editorconfig` sets all three to explicit, but only `var` is analyzer-enforced — the analyzer never reports the implicit forms. Develop (`dotnet-build-nuget` from github-workflows) guards target-typed `new(` and implicit `new[]` with a **grep step** that fails the build, and collection expressions `[…]` with a second one (`code-style-dotnet`'s pattern: attributes, indexers, array types and list patterns never match it). Do not introduce any of them.

## Extend the framework's options, never replace its call

The baseline is an **extension on the type Serilog already hands the host** — `LoggerConfiguration.WithDefaults()` — and never an `Add…` method that wraps the framework's own. The host keeps writing `AddSerilog(…)`, so what it composes stays readable in its `ProgramBuilder`; only the policy moves here. quartz-dotnet and `http-dotnet` follow the same rule with their options extensions.

An `AddSerilogContext` facade that replaced `AddSerilog` was removed in 7.0.0 for breaking it: no host had adopted it, each had hand-rolled the enrichers instead. **Don't add another.** A policy belongs in an extension when Serilog cannot read it from configuration — the entry assembly's `Version` and `Application`, and the enrichers every app shares; when it can — sinks, levels and overrides — leave it in `appsettings`, where it can differ per app and per environment.

## Dependencies on the family

Nothing here depends on another `JorgeCostaMacia.*` package, and nothing in the family needs this one: `Quartz.Serilog` (quartz-dotnet) takes the third-party `Serilog`, not this baseline. That is what lets this repo release on its own. Keep it that way.

## Dependencies — Central Package Management

Third-party package versions are centralized in **`Directory.Packages.props`** (repo root, `ManagePackageVersionsCentrally=true`): add or bump them **there** as `<PackageVersion>`, and reference packages in csproj **without** a `Version`.

**The strict gates are on**: `TreatWarningsAsErrors` and the NuGet vulnerability audit on every restore (direct and transitive, every severity), so any warning — an advisory included — fails the build. The fix is a version bump or a transitive override in CPM, never `NoWarn`. The root `nuget.config` clears every inherited source and keeps nuget.org alone: this package consumes nothing else, and an inherited second source would raise `NU1507`. It is **deny-read** for agents — hand changes to it to the user.

## CI / publishing

The workflows call the reusable ones of [github-workflows](https://github.com/JorgeCostaMacia/github-workflows) (`@v1`): `pull-request.yml` runs `github-pull-request` on every pull request to develop and main (a Conventional Commit title, and main only from develop or `hotfix/*`); `develop.yml` runs `dotnet-build-nuget` on develop and PRs (the explicit-types and collection-expression greps, build, the `dotnet format` check, test, pack — no publish); `main.yml` runs the same build on a push to `main` and then pushes the `nuget` artifact to nuget.org with Trusted Publishing (`NuGet/login`, OIDC) — that job stays here because the nuget.org policy names this repo's `main.yml`; `release.yml` creates the GitHub Release of each `vX.Y.Z` tag, its notes the tag's `CHANGELOG.md` section. The publish job runs in the **`nuget` environment**: it accepts only `main`, each publish shows under Deployments, and the nuget.org Trusted Publishing policy names it, so a token minted outside it cannot publish. Merging the release pull request into main is the approval to publish: the environment asks for no second one. **The (central) `VersionPrefix` is the publish gate**: `--skip-duplicate` leaves an existing version alone, so only a release that moved it publishes.

The actions that `main.yml` uses directly (`actions/download-artifact`, `NuGet/login`) are pinned by commit SHA, with the version as a comment, and the repository setting requires it. `.github/dependabot.yml` proposes the updates of the actions and of `Directory.Packages.props` to develop, with a 3-day wait, like the package age of `build-dotnet`.

## Branching & releases — git-workflow

This repository follows the **`git-workflow` skill** of [agent-harness](https://github.com/JorgeCostaMacia/agent-harness) for every branch, pull request, release and tag — never improvise. `main` holds what is released and `develop` what comes next; nothing is committed to either directly, and the `main and develop` ruleset enforces it. Every pull request names its base.

- Feature/bugfix → `feature/`|`bugfix/<name>-<ts>` from develop → pull request to develop, squashed. Its title is a Conventional Commit, because the squash turns it into the commit on develop.
- Release → `release/<version>` from develop → bump the **single** `VersionPrefix` in the **root** `Directory.Build.props` (the one holding the solution identity — all packages version in lockstep), with the `CHANGELOG.md` entry when the version asks something of consumers → pull request to develop, squashed → pull request from develop to main, merged with a merge commit: the push to main publishes the packages → annotated tag `v<version>` on that merge commit, which creates the GitHub Release. One bump versions everything; the `ProjectReference` cross-deps follow automatically.
- Hotfix → `hotfix/<name>-<ts>` from main → pull request to main, squashed → tag → back-merge pull request from main to develop, merged with a merge commit.
- Branch prefixes only: `feature` / `bugfix` / `release` / `hotfix`.
- The agent never pushes to main or develop, never merges a pull request unless the person asks for that merge, and gives the person the push command when a push is denied.

## Git etiquette

- Commit under **your own identity** — don't hardcode anyone's name/email.
- Keep history clean — **no** `Co-Authored-By` / AI-assistant trailers in commits or messages.
- Commit messages and pull request titles follow the `git-commit` skill (Conventional Commits).
- Permissions: `.claude/settings.json` is a copy of [agent-settings](https://github.com/JorgeCostaMacia/agent-settings). It asks before a push, so the agent does every local step and gives the person the push command.

## Relevant skills

Skills that apply to this repo — let them trigger, or invoke explicitly. The first group is from `jorgecostamacia-code-skills` ([code-harness](https://github.com/JorgeCostaMacia/code-harness): each `-dotnet` skill brings the generic one it realizes) and `jorgecostamacia-agent-skills` ([agent-harness](https://github.com/JorgeCostaMacia/agent-harness): git, planning and writing); the rest from `dotnet-agent-skills` (the `dotnet/skills` marketplace).

A skill listed here but missing on this machine is one command away: `claude plugin marketplace add JorgeCostaMacia/code-harness` (or `JorgeCostaMacia/agent-harness`, `dotnet/skills`) once, then `claude plugin install <plugin>@<marketplace>` (for example `dotnet@jorgecostamacia-code-skills`, `git@jorgecostamacia-agent-skills`).

- **`logging-dotnet`** (with **`logging`**) — **the spec this package implements**: its *Wiring* section is `WithDefaults()` — `FromLogContext`, without which no pushed property reaches the line, the thread and process ids, structured exception details, and the entry assembly's `Version` and `Application` — and its *Configuration* section is what stays in `appsettings`. A change here is a change in what that skill describes: keep the two in step.
- **`code-style-dotnet`** — how the C# is written: explicit types, the 120-column width with declarations and constructions vertical, comments wrapped too, the gates.
- **`build-dotnet`** — the three-tier `Directory.Build.props`, the single `VersionPrefix`, CPM, the three-day package age, the NuGet audit as a build gate, the library's packing metadata, and the `nuget.config` base.
- **`testing-dotnet`** (with **`testing`**) — xUnit v4 (the `xunit.v3` package) on Microsoft.Testing.Platform, the test project layout, behaviour asserted through a real logger and an in-memory sink.
- **`solid`** — design review of the public surface.
- **`git-workflow`** — all branch, pull request, release and tag work.
- **`git-commit`** / **`create-pull-request`** — commit messages and pull request bodies.
- **`changelog`** — the `CHANGELOG.md` entry a release adds when it asks something of the packages' consumers (a major, a new requirement, a changed default), written with the version bump, one paragraph per line: the Release takes that section as its notes.
- **`markdown`** — how every `.md` here is written, the package READMEs included: one paragraph per line, never wrapped by hand.
- **`dotnet`** — C# language server + general .NET development.
- **`dotnet-msbuild`** — `Directory.Build.props`, project-file quality, CPM.
- **`dotnet-nuget`** — dependency management.
- **`dotnet-test`** / **`dotnet-test-migration`** — tests; the xUnit v4 / MTP v2 setup.
- **`dotnet-upgrade`** — target-framework migrations.

Not relevant to this repo (skip): `ddd` / `ddd-dotnet`, `validation-dotnet`, `clean-architecture-dotnet` (one extension method, no modules or composition contexts), `efcore-dotnet` / `efcore-postgres-dotnet`, `messaging` / `bus-dotnet` / `bus-kafka-dotnet`, `dotnet-aspnetcore` (that's http-dotnet), `dotnet-data`, `dotnet-ai`, `dotnet-maui`, `dotnet-blazor`, `dotnet-template-engine`, `dotnet11`, `dotnet-diag`, `dotnet-advanced`.

## Build & test

```bash
dotnet format serilog-dotnet.slnx                  # apply .editorconfig (using order, whitespace) — run before committing
dotnet build  serilog-dotnet.slnx -c Release
dotnet test   serilog-dotnet.slnx -c Release       # MTP v2 via global.json (needs the .NET 11 SDK, the .NET 10 runtime); --logger is VSTest-only (MTP0001)
dotnet pack   serilog-dotnet.slnx -c Release        # packs the package; the tests are IsPackable=false
```

The tests need nothing external: they build a real logger with `WithDefaults()` and read what reached an in-memory sink.

Run **`dotnet format` before committing** — it applies the `.editorconfig` (using ordering, whitespace, line endings), the CLI equivalent of Visual Studio's *Code Cleanup*, and it is the normalizer for a `.cs` a shell tool wrote with LF. Develop checks it after the build with `dotnet format --verify-no-changes --no-restore`: the solution is clean, so the check only ever fails on what the push itself brought. `.gitattributes` checks `*.cs` out as CRLF (`eol=crlf`), so the Linux runner sees what the `.editorconfig` requires.
