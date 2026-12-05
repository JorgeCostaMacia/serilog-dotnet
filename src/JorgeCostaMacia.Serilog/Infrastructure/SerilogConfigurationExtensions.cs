using System.Reflection;
using Serilog;
using Serilog.Exceptions;
using Serilog.Exceptions.Core;
using Serilog.Exceptions.Destructurers;

namespace JorgeCostaMacia.Serilog.Infrastructure;

/// <summary>
/// Extensions for <see cref="LoggerConfiguration"/> that apply a logging baseline.
/// </summary>
/// <remarks>
/// Kept as a <see cref="LoggerConfiguration"/> extension (not a hidden <c>Add…</c> facade) so the host's
/// own <c>AddSerilog</c> call stays visible in its <c>Program</c> while the baseline lives here — the same
/// shape as http-dotnet's options extensions.
/// <para>
/// The baseline owns the enrichment, so <b>do not repeat it in configuration</b>: an app's <c>Serilog</c>
/// section needs only <c>Using</c> for its sinks, <c>MinimumLevel</c>, <c>Override</c> and <c>WriteTo</c>.
/// The <c>Enrich</c> array and the enricher assemblies in <c>Using</c> come from here instead, which is
/// what stops the same four entries being copied into every app's appsettings pair.
/// </para>
/// </remarks>
public static class SerilogConfigurationExtensions
{
    /// <summary>
    /// Applies the baseline: <c>FromLogContext</c>, so the correlation identifiers pushed into a scope
    /// reach every statement inside it; the thread, process and exception-detail enrichers; and the
    /// <c>Version</c> and <c>Application</c> properties taken from the entry assembly — the host or
    /// worker that starts the process, which no configuration file can read.
    /// </summary>
    /// <param name="configuration">The logger configuration to enrich.</param>
    /// <returns>The same <paramref name="configuration"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// <c>Version</c> is the entry assembly's informational version without its <c>+</c> build metadata
    /// (the commit), or its assembly version as <c>major.minor.build</c> when it has none. With no entry
    /// assembly (a process started from unmanaged code), neither property is added.
    /// <para>
    /// The first value of a property wins: Serilog adds an enricher's property only <i>if absent</i>. So a
    /// <c>Serilog:Properties</c> entry overrides <c>Application</c> or <c>Version</c> only when
    /// <c>ReadFrom.Configuration</c> comes before this call, as in the README; do not add one by habit. The
    /// two names are reserved: a message-template argument or a <c>LogContext</c> property with the same name
    /// replaces the value on that event.
    /// </para>
    /// </remarks>
    public static LoggerConfiguration WithDefaults(this LoggerConfiguration configuration) => WithDefaults(
        configuration,
        Array.Empty<IExceptionDestructurer>());

    /// <summary>
    /// Applies the baseline, as <see cref="WithDefaults(LoggerConfiguration)"/> does, with more exception
    /// destructurers next to the defaults of Serilog.Exceptions.
    /// </summary>
    /// <param name="configuration">The logger configuration to enrich.</param>
    /// <param name="destructurers">
    /// The destructurers for the exception types of a library that the defaults read badly, such as the
    /// <c>DbUpdateExceptionDestructurer</c> of <c>Serilog.Exceptions.EntityFrameworkCore</c>.
    /// </param>
    /// <returns>The same <paramref name="configuration"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configuration"/> or <paramref name="destructurers"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destructurers"/> holds a <see langword="null"/>, or a destructurer for an exception type
    /// that another destructurer already covers.
    /// </exception>
    /// <remarks>
    /// Without a destructurer for it, an exception is read by reflection, property by property. For
    /// <c>DbUpdateException</c> of EF Core, that walks from its entries into the <c>DbContext</c> and writes
    /// every tracked entity (more than 1 MB for one failed save of 51 rows on PostgreSQL). Its destructurer writes
    /// only the entries of the failed batch, with their values. Every other part of the baseline is the same
    /// as in <see cref="WithDefaults(LoggerConfiguration)"/>.
    /// </remarks>
    public static LoggerConfiguration WithDefaults(
        this LoggerConfiguration configuration,
        params IExceptionDestructurer[] destructurers
    )
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(destructurers);

        if (Array.IndexOf(destructurers, null) >= 0)
        {
            throw new ArgumentException("A destructurer is null.", nameof(destructurers));
        }

        // The same options as the parameterless WithExceptionDetails(): the default destructurers, and no
        // StackTrace, which the event's exception already carries.
        DestructuringOptionsBuilder options = new DestructuringOptionsBuilder()
            .WithDefaultDestructurers()
            .WithIgnoreStackTraceAndTargetSiteExceptionFilter()
            .WithDestructurers(destructurers);

        configuration
            .Enrich.FromLogContext()
            .Enrich.WithThreadId()
            .Enrich.WithProcessId()
            .Enrich.WithExceptionDetails(options);

        Assembly? entryAssembly = Assembly.GetEntryAssembly();

        if (entryAssembly is not null)
        {
            AssemblyName name = entryAssembly.GetName();
            string? version = Version(entryAssembly, name);

            if (version is not null)
            {
                configuration.Enrich.WithProperty("Version", version);
            }

            if (name.Name is not null)
            {
                configuration.Enrich.WithProperty("Application", name.Name);
            }
        }

        return configuration;
    }

    private static string? Version(
        Assembly assembly,
        AssemblyName name
    )
    {
        string? informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (informational is not null)
        {
            int metadata = informational.IndexOf('+', StringComparison.Ordinal);
            string version = (metadata < 0 ? informational : informational[..metadata]).Trim();

            if (version.Length > 0)
            {
                return version;
            }
        }

        return name.Version?.ToString(3);
    }
}
