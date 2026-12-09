# logging-baseline Specification

## Purpose

Defines the logging baseline that one `WithDefaults()` call adds to the `LoggerConfiguration` that the host already writes: the properties on each log event, the exception details, and the errors for invalid arguments.

## Requirements

### Requirement: The baseline extends the host's configuration
`WithDefaults()` SHALL return the same `LoggerConfiguration` that it extends, so the host chains its own calls after it.

#### Scenario: Chaining
- GIVEN a new `LoggerConfiguration`, WHEN `WithDefaults()` is called on it, THEN the result is that same instance

### Requirement: A null configuration is rejected
`WithDefaults()` SHALL throw `ArgumentNullException` with the parameter name `configuration` when it is called on a null configuration.

#### Scenario: Null configuration
- GIVEN a null `LoggerConfiguration`, WHEN `WithDefaults()` is called on it, THEN it throws `ArgumentNullException` with `ParamName` `configuration`

### Requirement: Each event carries the version of the application
Each log event SHALL carry `Version`: the informational version of the entry assembly without its `+` suffix, or, when the entry assembly has no informational version, its assembly version as major.minor.build.

#### Scenario: Informational version with a commit suffix
- GIVEN an entry assembly with the informational version `1.2.3-beta.1+0a1b2c3`, WHEN an event is logged, THEN its `Version` is `1.2.3-beta.1`

#### Scenario: No informational version
- GIVEN an entry assembly with the assembly version `4.5.6.7` and no informational version, WHEN an event is logged, THEN its `Version` is `4.5.6`

### Requirement: Each event carries the name of the application
Each log event SHALL carry `Application`: the name of the entry assembly.

#### Scenario: Entry assembly name
- GIVEN an entry assembly named `Sample.Api`, WHEN an event is logged, THEN its `Application` is `Sample.Api`

### Requirement: No entry assembly, no version and no application
When the process has no entry assembly, the log events SHALL have no `Version` and no `Application` property, and SHALL still carry the other properties of the baseline.

#### Scenario: Process with no entry assembly
- GIVEN a process with no entry assembly, WHEN an event is logged, THEN it has no `Version` and no `Application`, and it has `ProcessId`

### Requirement: The first value of a property wins
A value of `Version` or `Application` that the configuration adds before `WithDefaults()` SHALL stay on the events, and a value that it adds after `WithDefaults()` SHALL not replace the baseline's.

#### Scenario: Value added before the baseline
- GIVEN an entry assembly named `Sample.Api` and a configuration that adds `Application` `Orders.Api` before `WithDefaults()`, WHEN an event is logged, THEN its `Application` is `Orders.Api`

#### Scenario: Value added after the baseline
- GIVEN an entry assembly named `Sample.Api` and a configuration that adds `Application` `Orders.Api` after `WithDefaults()`, WHEN an event is logged, THEN its `Application` is `Sample.Api`

### Requirement: A log context property replaces the default of the same name
A property pushed into the log context with the name of a baseline property SHALL replace the baseline's value on the events logged inside that scope.

#### Scenario: Version pushed into the log context
- GIVEN an entry assembly with the version `1.0.0` and `Version` `contract-v2` pushed into the log context, WHEN an event is logged inside that scope, THEN its `Version` is `contract-v2`

### Requirement: Each event carries the log context
Each log event SHALL carry the properties pushed into the log context of the scope where it is logged.

#### Scenario: Correlation identifier pushed into the log context
- GIVEN a `CorrelationId` with a new GUID value pushed into the log context, WHEN an event is logged inside that scope, THEN its `CorrelationId` is that GUID

### Requirement: Each event carries the thread and the process
Each log event SHALL carry `ThreadId`, the managed thread that logged it, and `ProcessId`, the current process.

#### Scenario: Thread and process identifiers
- GIVEN the baseline, WHEN an event is logged on the current thread, THEN its `ThreadId` is the current managed thread id and its `ProcessId` is the current process id

### Requirement: A logged exception carries its details without the stack trace
An event logged with an exception SHALL carry `ExceptionDetail`, the structured details of that exception, without its stack trace, which the event's exception already carries.

#### Scenario: Exception details
- GIVEN the baseline, WHEN an event is logged with an `InvalidOperationException` with the message `boom`, THEN it has `ExceptionDetail`, and its text holds `boom`

#### Scenario: Stack trace left out
- GIVEN an `InvalidOperationException` with the message `boom` that was thrown and caught, WHEN an event is logged with it, THEN its `ExceptionDetail` holds no `StackTrace`

### Requirement: A destructurer reads its exception type
`WithDefaults(destructurers)` SHALL read the exception types of the given destructurers with them instead of with reflection, and SHALL keep the rest of the baseline.

#### Scenario: Destructurer for an exception type
- GIVEN a destructurer for `OrderRejectedException` that writes only its order id, WHEN an event is logged with an `OrderRejectedException` for `order-42` with a payload of 10,000 `x`, THEN its `ExceptionDetail` holds `order-42` and not the payload, holds no `StackTrace`, and the event has `ProcessId`

### Requirement: Invalid destructurers are rejected
`WithDefaults(destructurers)` SHALL reject invalid destructurers when it runs, before any event is logged.

#### Scenario: Null array
- GIVEN a null array of destructurers, WHEN `WithDefaults(destructurers)` is called, THEN it throws `ArgumentNullException` with `ParamName` `destructurers`

#### Scenario: Null destructurer
- GIVEN an array that holds a destructurer and a null, WHEN `WithDefaults(destructurers)` is called, THEN it throws `ArgumentException` with `ParamName` `destructurers`

#### Scenario: Two destructurers for one type
- GIVEN two destructurers for `OrderRejectedException`, WHEN `WithDefaults(destructurers)` is called, THEN it throws `ArgumentException`
