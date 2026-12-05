<p align="center">
  <img src="https://raw.githubusercontent.com/JorgeCostaMacia/serilog-dotnet/main/assets/social-preview.png" width="100%" alt="serilog-dotnet" />
</p>

# serilog-dotnet

> Extensions for [Serilog](https://serilog.net/) — a logging baseline as one `LoggerConfiguration` call: the log context, thread, process and exception-detail enrichers, plus the entry assembly's version and name — shipped under `JorgeCostaMacia.Serilog`.

[![License](https://img.shields.io/github/license/JorgeCostaMacia/serilog-dotnet.svg)](LICENSE.txt)
[![Release](https://github.com/JorgeCostaMacia/serilog-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/serilog-dotnet/actions/workflows/release.yml)

Part of the `JorgeCostaMacia.*` family, alongside [ddd-dotnet](https://github.com/JorgeCostaMacia/ddd-dotnet) (DDD building blocks), [quartz-dotnet](https://github.com/JorgeCostaMacia/quartz-dotnet) (Quartz.NET extensions), [bus-dotnet](https://github.com/JorgeCostaMacia/bus-dotnet) (messaging) and [http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet) (ASP.NET Core).

An independent project: it builds on Serilog through its own extension point (an extension method on the `LoggerConfiguration` the host already writes) and is not affiliated with the Serilog project.

## Requirements

A project on **.NET 10** or **.NET 11**. To build this repository, see [CONTRIBUTING.md](CONTRIBUTING.md).

## Packages

| Package | What it does |
| --- | --- |
| [JorgeCostaMacia.Serilog](https://www.nuget.org/packages/JorgeCostaMacia.Serilog/) | The logging baseline as a `LoggerConfiguration` extension (enrichers + entry-assembly properties; sinks and levels stay in config). |

## Upgrading

What each version asks of you, when it asks anything, and what it changes are in [CHANGELOG.md](CHANGELOG.md). Every run on `main` that makes no release also publishes a prerelease, `X.Y.Z-dev.<run>`, to try a change before its release; depend only on the stable versions. The runs go one at a time: after quick merges, only the last one publishes, and its prerelease has the changes of the ones before.

## Contact

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
