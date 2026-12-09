# Changelog

Every released version, newest first. Each entry starts with what a consumer of this package has to do, when there is something, then lists every change that reaches them. Changes to the docs, CI, tests or build alone are not listed. Up to 10.3.1, an entry listed only what to act on, and versions with nothing to act on were not listed.

## [10.4.1](https://github.com/JorgeCostaMacia/serilog-dotnet/compare/v10.4.0...v10.4.1) (2026-12-09)


### Fixed

* **deps:** bump Serilog to 4.4.2 ([#19](https://github.com/JorgeCostaMacia/serilog-dotnet/issues/19)) ([1f01a1d](https://github.com/JorgeCostaMacia/serilog-dotnet/commit/1f01a1dca04edb975c2d2902d6a25a51ceb740a7))

## [10.4.0](https://github.com/JorgeCostaMacia/serilog-dotnet/compare/v10.3.2...v10.4.0) (2026-12-05)


### Added

* let WithDefaults take exception destructurers next to the defaults ([#12](https://github.com/JorgeCostaMacia/serilog-dotnet/issues/12)) ([99bb207](https://github.com/JorgeCostaMacia/serilog-dotnet/commit/99bb207bab87e8c2e12bfa28ba46498451145636))

## [10.3.2](https://github.com/JorgeCostaMacia/serilog-dotnet/compare/v10.3.1...v10.3.2) (2026-12-05)

`Version` is now the entry assembly's informational version without its `+` build metadata. For most services it does not change: `1.4.0` stays `1.4.0`. It changes when the informational version differs from the assembly version: a prerelease logs `1.5.0-dev.12` where it logged `1.5.0`, a `<Version>` with a suffix logs the suffix, and an `<AssemblyVersion>` set apart from `<Version>` no longer shows. A query, a dashboard or an alert that filters on the old value of `Version` needs the new one.

A process with no entry assembly (started from unmanaged code) no longer logs `Version` `"0.0.0"` and an empty `Application`: both properties are absent.


### Fixed

* leave out Version and Application when the process has no entry assembly ([b3193c8](https://github.com/JorgeCostaMacia/serilog-dotnet/commit/b3193c8d1e7c5f59b2c553a612326551379b203e))
* take Version from the entry assembly's informational version, without its build metadata ([b3193c8](https://github.com/JorgeCostaMacia/serilog-dotnet/commit/b3193c8d1e7c5f59b2c553a612326551379b203e))

## 10.3.0

The package now targets .NET 11 as well as .NET 10. Nothing to change: NuGet picks the assembly of your runtime.

## 10.2.0

`JorgeCostaMacia.Serilog` continues here from shared-net, with the same id and namespaces and the code of 10.1.5: bump the version, nothing else changes.
