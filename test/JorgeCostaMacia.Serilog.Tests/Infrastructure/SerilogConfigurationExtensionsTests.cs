using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using JorgeCostaMacia.Serilog.Infrastructure;
using Serilog;
using Serilog.Context;
using Serilog.Core;
using Serilog.Events;
using Serilog.Exceptions.Core;
using Serilog.Exceptions.Destructurers;
using Serilog.Sinks.InMemory;

namespace JorgeCostaMacia.Serilog.Tests.Infrastructure;

/// <summary>
/// The logging baseline. It is a <see cref="LoggerConfiguration"/> extension rather than a
/// one-call bootstrap on purpose: the host keeps writing its own <c>AddSerilog</c>, so the composition
/// stays visible where it happens. The assertions run a real logger into an in-memory sink, so what is
/// checked is the properties that reach a log event — not that the method returned something.
/// </summary>
/// <remarks>
/// Some tests replace the process's entry assembly, so the class runs in a collection of its own with
/// parallelization off, and each test puts the entry assembly back.
/// </remarks>
[Collection(nameof(EntryAssemblyCollection))]
public sealed class SerilogConfigurationExtensionsTests
{
    [Fact]
    public void WithDefaults_ReturnsTheSameConfiguration_SoItChains()
    {
        LoggerConfiguration configuration = new LoggerConfiguration();

        Assert.Same(configuration, configuration.WithDefaults());
    }

    [Fact]
    public void WithDefaults_WithANullConfiguration_Throws()
    {
        LoggerConfiguration? configuration = null;

        Assert.Throws<ArgumentNullException>("configuration", () => configuration!.WithDefaults());
    }

    // The two properties no appsettings entry can produce: both are read off the running entry assembly.
    // The informational version is the one a release sets; its "+commit" build metadata is cut.
    [Fact]
    public void WithDefaults_OnALoggedEvent_StampsTheEntryAssemblyInformationalVersionAndName()
    {
        Assembly entryAssembly = EntryAssembly("Sample.Api", new Version(1, 2, 0, 0), "1.2.3-beta.1+0a1b2c3");

        LogEvent logEvent = WithEntryAssembly(
            entryAssembly,
            () => LogOne(configuration => configuration.WithDefaults()));

        Assert.Equal("1.2.3-beta.1", Scalar(logEvent, "Version"));
        Assert.Equal("Sample.Api", Scalar(logEvent, "Application"));
    }

    [Fact]
    public void WithDefaults_WhenTheEntryAssemblyHasNoInformationalVersion_StampsItsAssemblyVersion()
    {
        Assembly entryAssembly = EntryAssembly("Sample.Worker", new Version(4, 5, 6, 7), null);

        LogEvent logEvent = WithEntryAssembly(
            entryAssembly,
            () => LogOne(configuration => configuration.WithDefaults()));

        Assert.Equal("4.5.6", Scalar(logEvent, "Version"));
        Assert.Equal("Sample.Worker", Scalar(logEvent, "Application"));
    }

    // A process started from unmanaged code has no entry assembly: no made-up name or version is better
    // than one that points at the wrong application.
    [Fact]
    public void WithDefaults_WithNoEntryAssembly_LeavesOutVersionAndApplication()
    {
        LogEvent logEvent = WithEntryAssembly(null, () => LogOne(configuration => configuration.WithDefaults()));

        Assert.False(logEvent.Properties.ContainsKey("Version"));
        Assert.False(logEvent.Properties.ContainsKey("Application"));
        Assert.True(logEvent.Properties.ContainsKey("ProcessId"));
    }

    // The first value of a property wins, so what comes before WithDefaults — such as the
    // Serilog:Properties section that ReadFrom.Configuration reads — overrides the default.
    [Fact]
    public void WithDefaults_AfterAnotherValueOfTheProperty_KeepsTheEarlierValue()
    {
        Assembly entryAssembly = EntryAssembly("Sample.Api", new Version(1, 0, 0, 0), "1.0.0");

        LogEvent logEvent = WithEntryAssembly(entryAssembly, () => LogOne(configuration => configuration
            .Enrich.WithProperty("Application", "Orders.Api")
            .WithDefaults()));

        Assert.Equal("Orders.Api", Scalar(logEvent, "Application"));
    }

    [Fact]
    public void WithDefaults_BeforeAnotherValueOfTheProperty_KeepsItsOwnValue()
    {
        Assembly entryAssembly = EntryAssembly("Sample.Api", new Version(1, 0, 0, 0), "1.0.0");

        LogEvent logEvent = WithEntryAssembly(entryAssembly, () => LogOne(configuration => configuration
            .WithDefaults()
            .Enrich.WithProperty("Application", "Orders.Api")));

        Assert.Equal("Sample.Api", Scalar(logEvent, "Application"));
    }

    // Version and Application are reserved names: a LogContext property (or a message-template argument)
    // with the same name replaces the default on that event.
    [Fact]
    public void WithDefaults_WithALogContextPropertyOfTheSameName_LetsItReplaceTheDefault()
    {
        Assembly entryAssembly = EntryAssembly("Sample.Api", new Version(1, 0, 0, 0), "1.0.0");

        LogEvent logEvent = WithEntryAssembly(entryAssembly, () =>
        {
            using (LogContext.PushProperty("Version", "contract-v2"))
            {
                return LogOne(configuration => configuration.WithDefaults());
            }
        });

        Assert.Equal("contract-v2", Scalar(logEvent, "Version"));
    }

    // The enrichers the baseline owns, so they stop being copied into every app's appsettings pair.
    [Fact]
    public void WithDefaults_OnALoggedEvent_AttachesTheThreadAndProcessIds()
    {
        LogEvent logEvent = LogOne(configuration => configuration.WithDefaults());

        Assert.Equal(Environment.CurrentManagedThreadId.ToString(), Scalar(logEvent, "ThreadId"));
        Assert.Equal(Environment.ProcessId.ToString(), Scalar(logEvent, "ProcessId"));
    }

    // WithExceptionDetails is the one worth having: it serializes the exception's own data rather than
    // just its message, so the log carries what the catch site saw.
    [Fact]
    public void WithDefaults_OnALoggedException_AttachesItsDetails()
    {
        InMemorySink sink = new InMemorySink();
        LogEvent logEvent;

        // The logger disposes the sink, which clears it: the event is read before.
        using (Logger logger = Create(configuration => configuration.WithDefaults(), sink))
        {
            logger.Error(new InvalidOperationException("boom"), "Failed");
            logEvent = Assert.Single(sink.LogEvents);
        }

        Assert.True(logEvent.Properties.ContainsKey("ExceptionDetail"));
        Assert.Contains("boom", logEvent.Properties["ExceptionDetail"].ToString());
    }

    // The stack is in the event's own exception: the detail leaves it out, as the parameterless
    // WithExceptionDetails() of Serilog.Exceptions does.
    [Fact]
    public void WithDefaults_OnALoggedException_LeavesTheStackTraceOutOfTheDetails()
    {
        LogEvent logEvent = LogOneException(Thrown(), configuration => configuration.WithDefaults());

        Assert.NotNull(logEvent.Exception!.StackTrace);
        Assert.DoesNotContain("StackTrace", logEvent.Properties["ExceptionDetail"].ToString());
    }

    // A library exception that reflection reads badly (EF Core's DbUpdateException walks into the whole
    // DbContext) gets its own destructurer, and the rest of the baseline stays the same.
    [Fact]
    public void WithDefaults_WithADestructurer_ReadsItsExceptionTypeWithIt()
    {
        OrderRejectedException exception = new OrderRejectedException("order-42", new string('x', 10_000));

        LogEvent byReflection = LogOneException(exception, configuration => configuration.WithDefaults());
        LogEvent byDestructurer = LogOneException(
            exception,
            configuration => configuration.WithDefaults(new OrderRejectedExceptionDestructurer()));

        Assert.Contains("xxxxxxxxxx", byReflection.Properties["ExceptionDetail"].ToString());
        string detail = byDestructurer.Properties["ExceptionDetail"].ToString();
        Assert.Contains("order-42", detail);
        Assert.DoesNotContain("xxxxxxxxxx", detail);
        Assert.DoesNotContain("StackTrace", detail);
        Assert.True(byDestructurer.Properties.ContainsKey("ProcessId"));
    }

    [Fact]
    public void WithDefaults_WithNullDestructurers_Throws()
    {
        LoggerConfiguration configuration = new LoggerConfiguration();

        Assert.Throws<ArgumentNullException>("destructurers", () => configuration.WithDefaults(null!));
    }

    [Fact]
    public void WithDefaults_WithANullDestructurer_Throws()
    {
        LoggerConfiguration configuration = new LoggerConfiguration();

        Assert.Throws<ArgumentException>(
            "destructurers",
            () => configuration.WithDefaults(new OrderRejectedExceptionDestructurer(), null!));
    }

    // Serilog.Exceptions keeps one destructurer per exception type: a second one for the same type is a
    // mistake in the host's setup, and it fails when the logger is configured, not when an error is logged.
    [Fact]
    public void WithDefaults_WithTwoDestructurersForOneType_Throws()
    {
        LoggerConfiguration configuration = new LoggerConfiguration();

        Assert.Throws<ArgumentException>(() => configuration.WithDefaults(
            new OrderRejectedExceptionDestructurer(),
            new OrderRejectedExceptionDestructurer()));
    }

    // FromLogContext is what makes the correlation style work: the identifiers are pushed once
    // per scope and every statement inside carries them without naming them.
    [Fact]
    public void WithDefaults_InsideALogContextScope_CarriesThePushedProperty()
    {
        Guid correlationId = Guid.NewGuid();
        LogEvent logEvent;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            logEvent = LogOne(configuration => configuration.WithDefaults());
        }

        Assert.Equal(correlationId.ToString(), Scalar(logEvent, "CorrelationId"));
    }

    private static LogEvent LogOne(Func<LoggerConfiguration, LoggerConfiguration> configure)
    {
        InMemorySink sink = new InMemorySink();

        // The logger disposes the sink, which clears it: the event is read before.
        using (Logger logger = Create(configure, sink))
        {
            logger.Information("Message");

            return Assert.Single(sink.LogEvents);
        }
    }

    private static LogEvent LogOneException(
        Exception exception,
        Func<LoggerConfiguration, LoggerConfiguration> configure
    )
    {
        InMemorySink sink = new InMemorySink();

        // The logger disposes the sink, which clears it: the event is read before.
        using (Logger logger = Create(configure, sink))
        {
            logger.Error(exception, "Failed");

            return Assert.Single(sink.LogEvents);
        }
    }

    private static Exception Thrown()
    {
        try
        {
            throw new InvalidOperationException("boom");
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    private static Logger Create(
        Func<LoggerConfiguration, LoggerConfiguration> configure,
        InMemorySink sink
    ) => configure(new LoggerConfiguration().MinimumLevel.Verbose())
        .WriteTo.Sink(sink)
        .CreateLogger();

    // WithDefaults reads the entry assembly when it runs, so the logger is built inside the swap.
    private static LogEvent WithEntryAssembly(
        Assembly? entryAssembly,
        Func<LogEvent> act
    )
    {
        Assembly? previous = Assembly.GetEntryAssembly();
        Assembly.SetEntryAssembly(entryAssembly);

        try
        {
            return act();
        }
        finally
        {
            Assembly.SetEntryAssembly(previous);
        }
    }

    // A real assembly with the given name and versions, emitted and loaded into a context of its own,
    // so the tests do not depend on how the test project itself is versioned.
    private static Assembly EntryAssembly(
        string name,
        Version version,
        string? informationalVersion
    )
    {
        PersistedAssemblyBuilder builder = new PersistedAssemblyBuilder(
            new AssemblyName(name) { Version = version },
            typeof(object).Assembly);

        if (informationalVersion is not null)
        {
            ConstructorInfo constructor = typeof(AssemblyInformationalVersionAttribute)
                .GetConstructor(new Type[] { typeof(string) })!;
            builder.SetCustomAttribute(new CustomAttributeBuilder(constructor, new object[] { informationalVersion }));
        }

        builder.DefineDynamicModule(name);

        using (MemoryStream stream = new MemoryStream())
        {
            builder.Save(stream);
            stream.Position = 0;

            return new AssemblyLoadContext(name).LoadFromStream(stream);
        }
    }

    private static string? Scalar(
        LogEvent logEvent,
        string property
    ) => ((ScalarValue)logEvent.Properties[property]).Value?.ToString();
}

/// <summary>
/// A library exception that carries a large object, as EF Core's DbUpdateException carries its DbContext.
/// </summary>
public sealed class OrderRejectedException : Exception
{
    public OrderRejectedException(
        string orderId,
        string payload
    ) : base("Order rejected")
    {
        OrderId = orderId;
        Payload = payload;
    }

    public string OrderId { get; }

    public string Payload { get; }
}

/// <summary>
/// Writes the order identifier of an <see cref="OrderRejectedException"/>, and not its payload.
/// </summary>
public sealed class OrderRejectedExceptionDestructurer : ExceptionDestructurer
{
    public override Type[] TargetTypes => new Type[] { typeof(OrderRejectedException) };

    public override void Destructure(
        Exception exception,
        IExceptionPropertiesBag propertiesBag,
        Func<Exception, IReadOnlyDictionary<string, object?>?> destructureException
    )
    {
        base.Destructure(exception, propertiesBag, destructureException);
        propertiesBag.AddProperty("OrderId", ((OrderRejectedException)exception).OrderId);
    }
}

/// <summary>
/// The tests that replace the entry assembly, which is process-wide, run alone.
/// </summary>
[CollectionDefinition(nameof(EntryAssemblyCollection), DisableParallelization = true)]
public sealed class EntryAssemblyCollection
{
}
