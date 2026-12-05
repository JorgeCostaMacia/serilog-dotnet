# JorgeCostaMacia.Serilog

A **Serilog baseline** as a `LoggerConfiguration` extension: one call inside your own `AddSerilog` attaches the enrichers every app shares, plus the entry assembly's version and name.

[![NuGet](https://img.shields.io/nuget/v/JorgeCostaMacia.Serilog.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Serilog/)
[![Downloads](https://img.shields.io/nuget/dt/JorgeCostaMacia.Serilog.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Serilog/)
[![Build](https://github.com/JorgeCostaMacia/serilog-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/serilog-dotnet/actions/workflows/release.yml)
[![License](https://img.shields.io/github/license/JorgeCostaMacia/serilog-dotnet.svg)](https://github.com/JorgeCostaMacia/serilog-dotnet/blob/main/LICENSE.txt)

---

## Install

```bash
dotnet add package JorgeCostaMacia.Serilog
```

## Usage

```csharp
using JorgeCostaMacia.Serilog.Infrastructure;

builder.Services.AddSerilog((_, config) => config
    .ReadFrom.Configuration(builder.Configuration)
    .WithDefaults());
```

`AddSerilog` comes from `Serilog.Extensions.Hosting` (or `Serilog.AspNetCore`), and `ReadFrom.Configuration` from `Serilog.Settings.Configuration`: the host references them. `WithDefaults()` is an extension on `LoggerConfiguration`, **not** an `Add…` facade: your `AddSerilog` call stays in your `Program`, so what the host composes is visible where it happens. It attaches `FromLogContext`, `ThreadId`, `ProcessId` and exception details, plus `Version` and `Application` read from the entry assembly — the two a configuration file cannot express.

Your `Serilog` section then declares only what varies per app and per environment:

```json
{
  "Serilog": {
    "Using": [ "Serilog.Sinks.Console" ],
    "MinimumLevel": {
      "Default": "Error",
      "Override": { "Microsoft.Hosting.Lifetime": "Information" }
    },
    "WriteTo": [
      { "Name": "Console", "Args": { "formatter": "Serilog.Formatting.Json.JsonFormatter, Serilog" } }
    ]
  }
}
```

No `Enrich` array and no enricher assemblies in `Using`.

`Version` is the entry assembly's informational version without its `+` build metadata (the commit), for example `1.4.0` or `1.5.0-dev.12`. When the assembly has no informational version, it is the assembly version as `major.minor.build`. When the process has no entry assembly (it was started from unmanaged code), `WithDefaults()` adds neither `Version` nor `Application`.

The first value of a property wins: Serilog adds an enricher's property only *if absent*. So with `ReadFrom.Configuration` first, as above, a `Properties:Application` or `Properties:Version` entry in the section overrides the default. Add one only when you want to replace the value, not by habit. `Version` and `Application` are reserved names: a message-template argument or a `LogContext` property with the same name replaces the value on that event, so give your own properties other names.

### Exceptions of a library

`ExceptionDetail` reads an exception by reflection, property by property, unless a destructurer knows its type. For some library exceptions that is far too much: EF Core's `DbUpdateException` walks from its entries into the `DbContext` and writes every tracked entity, more than 1 MB for one failed save of 51 rows on PostgreSQL. Pass the destructurer of such a type to `WithDefaults`, next to the defaults:

```csharp
using Serilog.Exceptions.EntityFrameworkCore.Destructurers; // the Serilog.Exceptions.EntityFrameworkCore package

builder.Services.AddSerilog((_, config) => config
    .ReadFrom.Configuration(builder.Configuration)
    .WithDefaults(new DbUpdateExceptionDestructurer()));
```

`DbUpdateExceptionDestructurer` writes only the entries of the failed batch, with their values: about 22 KB in the same case. A service that uses EF Core passes it; this package does not reference EF Core, so a service without it pulls nothing in. Any `IExceptionDestructurer` works the same way, one of the other `Serilog.Exceptions.*` packages or your own, one per exception type: a second destructurer for a type that another one covers throws `ArgumentException` when `WithDefaults` runs.

Bundled Serilog packages: `Exceptions` and the `Process` / `Thread` enrichers — the ones the baseline needs. Your sinks, and `Serilog.Settings.Configuration` for the section above, stay with the host that chooses them.

## Requirements

A project on **.NET 10** or **.NET 11**.

## About

`JorgeCostaMacia.Serilog` is part of **[serilog-dotnet](https://github.com/JorgeCostaMacia/serilog-dotnet)** — extensions for Serilog: one `LoggerConfiguration` call that attaches the enrichers every app shares and the entry assembly's version and name. An independent project, not affiliated with Serilog.

- **Repository:** [github.com/JorgeCostaMacia/serilog-dotnet](https://github.com/JorgeCostaMacia/serilog-dotnet)
- **Issues & requests:** [open an issue](https://github.com/JorgeCostaMacia/serilog-dotnet/issues)
- **Contributing:** [CONTRIBUTING.md](https://github.com/JorgeCostaMacia/serilog-dotnet/blob/main/CONTRIBUTING.md)
- **Security:** [report a vulnerability](https://github.com/JorgeCostaMacia/serilog-dotnet/security/advisories/new)

**Author:** Jorge Costa Maciá

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
