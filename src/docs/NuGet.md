# FluentExceptionHandler

A fluent, type-safe exception handling library for ASP.NET Core that integrates with `IExceptionHandler` and `ProblemDetails`. Configure exception handlers per exception type with custom status codes, logging, and rich problem details responses.

## ✨ Features

- **Fluent API** — Configure exception handlers with a clean, discoverable builder pattern
- **Type-safe handlers** — Generic `HandlerFor<TException>` with compile-time type checking
- **Exception filtering** — Optional predicates to match specific exception conditions
- **Custom status codes** — Map exceptions to appropriate HTTP status codes per handler
- **Per-handler logging** — Opt-in `LogWith` hook wired to the handler's `ILogger` (logger category = `TException` for typed handlers)
- **Rich ProblemDetails** — Full customization of RFC 9457 `ProblemDetails` responses
- **Extension support** — Add custom data to problem details via extensions
- **Fallback handling** — Catch-all handler for unmatched exceptions
- **Endpoint metadata** — Attach metadata to ProblemDetails context
- **Framework integration** — Works with ASP.NET Core's `IExceptionHandler` and `IProblemDetailsService`
- **Multi-targeting** — Supports .NET 8 and .NET 9 with unified status code precedence across both

## 🤔 Why this dependency?

ASP.NET Core centralizes *customization of* RFC 9457 responses in a single `CustomizeProblemDetails` callback, so every team edit touches the same shared `if`/`else`. This library keeps one registration block but gives each exception type its own `HandlerFor<T>()` handler, so teams append their own chain instead of editing shared dispatch logic — and error contracts stay out of middleware, delegates, and controllers.

| Concern | Native `AddProblemDetails` | FluentExceptionHandler |
|---------|--------------------------|------------------------|
| Error handling entry point | One `CustomizeProblemDetails` callback with shared `if`/`else` type dispatch | Per-type `HandlerFor<T>()` chains, evaluated in registration order |
| Adding new exception | Edit the shared callback → overlapping diffs, merge conflicts likely | Append a new chain → smaller, additive diffs |
| Status code mapping | Set `ctx.HttpContext.Response.StatusCode` or (.NET 9) `StatusCodeSelector`; setting `ctx.ProblemDetails.Status` alone changes only the JSON body | `.SetResponseStatusCode(_ => 400)` sets the response status directly |
| Logging | Resolve `ILogger` from `ctx.HttpContext.RequestServices` inside the callback | `.LogWith((logger, ex) => logger.LogError(...))` wired to the handler's logger |
| Extensions & metadata | Manual `ctx.ProblemDetails.Extensions.Add(...)` / assigning `ctx.AdditionalMetadata` | `.AddExtension(...)` + `.AddEndpointMetadata(...)` |
| Fallback for unhandled | No fallback concept — a trailing `else` must first exclude non-exception problems (e.g. status-page 404s) | `.AddFallbackHandler()` matches exceptions not handled earlier |

If your API only handles 1–2 exceptions, stick with native. When you have dozens of mapped exceptions across multiple developers, the fluent model reduces merge conflicts, keeps error contracts local, and makes the full mapping easy to read at a glance.

## 🔀 Migration: Native → Fluent

### Native approach (all-in-one callback)

```csharp
builder.Services.AddProblemDetails(configure => configure.CustomizeProblemDetails = ctx =>
{
    var error = ctx.Exception;

    // status pages / model validation produce problems without an exception
    if (error is null) return;

    ctx.ProblemDetails.Title = "Error";
    ctx.ProblemDetails.Detail = "An unexpected error occurred.";

    if (error is ArgumentException)
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        ctx.ProblemDetails.Status = StatusCodes.Status400BadRequest;
        ctx.ProblemDetails.Title = "Validation Error";
    }
    else if (error is InvalidOperationException)
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        ctx.ProblemDetails.Status = StatusCodes.Status503ServiceUnavailable;
    }
    // every new exception type → another else-if everyone must merge
});

var app = builder.Build();
app.UseExceptionHandler();
```

### Equivalent with FluentExceptionHandler

Replace the `AddProblemDetails(configure => ...)` call outright — `AddFluentExceptionHandler` registers the ProblemDetails services itself, and `app.UseExceptionHandler()` stays exactly the same. Do **not** keep both registrations: the old `CustomizeProblemDetails` callback still runs on every write (this library writes through `IProblemDetailsService`) and would overwrite the fluent configuration.

```csharp
using FluentExceptionHandler;

builder.Services.AddFluentExceptionHandler(config => config
    // exact type only — native `is` also matched derived types (see notes below)
    .HandlerFor<ArgumentException>()
        .SetResponseStatusCode(_ => StatusCodes.Status400BadRequest)
        .LogWith((logger, ex) => logger.LogError(ex, "Validation failed: {Message}", ex.Message))
        .SetProblemDetailsContext(ctx => ctx
            .SetProblemDetails(pd => pd
                .SetTitle("Validation Error")
                .SetDetail((ex, _) => $"Validation failed: {ex.Message}")
                .AddExtension("paramName", ex => ((ArgumentException)ex).ParamName))
            .AddEndpointMetadata("error-type:validation"))

    .HandlerFor<InvalidOperationException>()
        .SetResponseStatusCode(_ => StatusCodes.Status503ServiceUnavailable)
        .SetProblemDetailsContext(ctx => ctx
            .SetProblemDetails(pd => pd
                .SetTitle("Service Unavailable")
                .SetDetail((ex, _) => ex.Message)))

    // catch-all for exceptions no chain above matched (register it last)
    .AddFallbackHandler());

var app = builder.Build();
app.UseExceptionHandler();
```

**Key differences:**

- **No shared callback to edit** — each exception type owns its chain; adding a type appends a block instead of inserting another `else if` everyone must merge.
- **Status code and body stay in sync** — `SetResponseStatusCode` sets `HttpContext.Response.StatusCode`, and `ProblemDetails.Status` is derived from it (natively you must set both by hand).
- **Logging rides with the handler** — `LogWith` runs only when the handler matches, using the handler's own `ILogger`; natively you would resolve it from `RequestServices` by hand (the native example above logged nothing, so this is an addition rather than a translation).
- **Richer bodies for free** — `SetDetail`, `AddExtension`, and `AddEndpointMetadata` replace hand-written `ProblemDetails` mutations.
- **Exact-type matching** — `HandlerFor<ArgumentException>()` matches only `ArgumentException` itself, while native `is` also caught `ArgumentNullException` and friends. For `is`-style matching use `.HandlerFor(ex => ex is ArgumentException)`; to narrow a handler further, add a predicate: `.HandlerFor<ArgumentException>(ex => ex.ParamName == "id")`.
- **Fallback body** — `AddFallbackHandler()` covers what the chains didn't; its body uses the library defaults (exception type name as title, message as detail) instead of your old shared `"Error"` / `"An unexpected error occurred."` text.

## 📋 Requirements

- .NET 8.0 or .NET 9.0
- ASP.NET Core (`Microsoft.AspNetCore.App` shared framework)

## 📦 Installation

Install the `FluentExceptionHandler` NuGet package into your ASP.NET Core project:

```bash
dotnet add package FluentExceptionHandler
```

Or add a `PackageReference` directly to your `.csproj`:

```xml
<PackageReference Include="FluentExceptionHandler" Version="0.2.1" />
```

## 🚀 Quick Start

```csharp
using FluentExceptionHandler;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFluentExceptionHandler(config => config
    // 💥 Handle InvalidOperationException as 503 Service Unavailable
    .HandlerFor<InvalidOperationException>()
        .SetResponseStatusCode(_ => StatusCodes.Status503ServiceUnavailable)
        .LogWith((logger, ex) => logger.LogError(ex, "Invalid operation encountered"))
        .SetProblemDetailsContext(ctx => ctx
            .SetProblemDetails(pd => pd
                .SetTitle("Operation Not Allowed")
                .SetDetail((ex, httpContext) => $"Service unavailable: {ex.Message}")
                .AddExtension("stackTrace", ex => ex.StackTrace)
                .AddExtension("timestamp", _ => DateTime.UtcNow.ToString("o")))
            .AddEndpointMetadata("error-type:invalid-operation"))

    // ⚠️ Handle ArgumentException with message filter as 400
    .HandlerFor<ArgumentException>(ex => ex.ParamName == "id")
        .SetResponseStatusCode(_ => StatusCodes.Status400BadRequest)
        .LogWith((logger, ex) => logger.LogWarning("Validation error: {Message}", ex.Message))
        .SetProblemDetailsContext(ctx => ctx
            .SetProblemDetails(pd => pd.SetTitle("Validation Failed")))

    // 🔎 Generic handler with custom predicate
    .HandlerFor(ex => ex.Message == "not-found")
        .SetResponseStatusCode(_ => StatusCodes.Status404NotFound)
        .SetProblemDetailsContext(ctx => ctx
            .SetProblemDetails(pd => pd.SetTitle("Resource Not Found")))

    // 🛡️ Fallback for any unhandled exceptions
    .AddFallbackHandler());

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/invalid-operation", () => throw new InvalidOperationException("Something went wrong"));

app.Run();
```

## 📖 Fluent API Reference

### 🔧 Registration

```csharp
services.AddFluentExceptionHandler(Action<GlobalExceptionHandlerBuilder> configureBuilder)
```

This registers:

- `IFluentExceptionHandler` as a singleton
- `FluentGlobalExceptionHandler` as an ASP.NET Core `IExceptionHandler`
- ASP.NET Core ProblemDetails services via `AddProblemDetails()`

### 🏗️ Global Builder Methods

| Method | Description |
|--------|-------------|
| `HandlerFor<TException>(Func<TException, bool>? errorFilter = null)` | Register a handler for a specific exception type |
| `HandlerFor(Func<Exception, bool>? errorFilter = null)` | Register a handler for the base `Exception` type with a filter |
| `AddFallbackHandler()` | Add a catch-all handler for unmatched exceptions |
| `Build()` | Build the configured `GlobalExceptionHandler` |

> Handlers are evaluated in registration order. The first handler whose filter matches will handle the exception.

> The per-handler builder (`IExceptionHandlerItemBuilder<TException>`) inherits these global methods, so a chain can freely call `HandlerFor`, `AddFallbackHandler`, or `Build` at any point — no detour back to the global builder is required.

### ⚙️ Per-Handler Configuration

| Method | Description |
|--------|-------------|
| `SetResponseStatusCode(Func<TException, int> statusCodeMapper)` | Map the exception to an HTTP status code |
| `LogWith(Action<ILogger, TException> handler)` | Configure custom logging for the exception |
| `SetProblemDetailsContext(Action<ProblemDetailsContextBuilder<TException>> configure)` | Configure the `ProblemDetailsContext` builder; returns the per-handler builder and the chain continues |

### 📄 ProblemDetails Context Builder

| Method | Description |
|--------|-------------|
| `SetProblemDetails(Action<ProblemDetailsBuilder<TException>> action)` | Configure the `ProblemDetailsBuilder` |
| `AddEndpointMetadata(object metadata)` | Attach endpoint metadata to the context (call multiple times for several values) |

### 🧱 ProblemDetails Builder

| Method | Description |
|--------|-------------|
| `SetTitle(string? title)` | Set a fixed title |
| `SetTitle(Func<string> titleFactory)` | Set a title factory |
| `SetDetail(Func<Exception, HttpContext, string> detailsFactory)` | Set the detail text factory with access to exception and HTTP context |
| `AddExtension(string key, Func<Exception, object?> valueFactory)` | Add an extension value (always included) |
| `AddExtension(Func<Exception, bool> condition, string key, Func<Exception, object?> valueFactory)` | Conditionally add an extension value only when the predicate returns `true` |

## 🧩 Advanced Examples

### 🔍 Exception Filtering

Match exceptions based on type and custom conditions:

```csharp
builder.Services.AddFluentExceptionHandler(config => config
    // 🎯 Exact type match only
    .HandlerFor<InvalidOperationException>()
        .SetResponseStatusCode(_ => StatusCodes.Status500InternalServerError)
        .SetProblemDetailsContext(_ => { })

    // 🎯 Type match with additional filter
    .HandlerFor<ArgumentException>(ex => ex.ParamName == "id")
        .SetResponseStatusCode(_ => StatusCodes.Status400BadRequest)
        .SetProblemDetailsContext(_ => { })

    // 🔎 Match any exception with specific message
    .HandlerFor(ex => ex.Message == "not-found")
        .SetResponseStatusCode(_ => StatusCodes.Status404NotFound)
        .SetProblemDetailsContext(_ => { })

    .AddFallbackHandler());
```

### 📄 Rich ProblemDetails with Extensions

Add custom data to problem details responses:

```csharp
.HandlerFor<DomainException>()
    .SetResponseStatusCode(_ => StatusCodes.Status422UnprocessableEntity)
    .SetProblemDetailsContext(ctx => ctx
        .SetProblemDetails(pd => pd
            .SetTitle("Domain Rule Violation")
            .SetDetail((ex, _) => ex.Message)
            .AddExtension("errorCode", ex => ((DomainException)ex).ErrorCode)
            .AddExtension("timestamp", _ => DateTime.UtcNow.ToString("o"))
            .AddExtension(ex => ex.StackTrace != null, "stackTrace", ex => ex.StackTrace))
        .AddEndpointMetadata("domain-error")
        .AddEndpointMetadata("severity:high"))
```

### 📝 Custom Logging

Configure logging per exception type:

```csharp
.HandlerFor<PaymentFailedException>()
    .SetResponseStatusCode(_ => StatusCodes.Status402PaymentRequired)
    .LogWith((logger, ex) =>
        logger.LogError(ex, "Payment processing failed for order {OrderId}", ex.OrderId))
```

**Execution order inside each matching handler:**

1. **Match** — the first handler whose filter returns `true` wins (handlers are evaluated in registration order)
2. **Log** — the configured logging delegate is invoked
3. **Status code** — resolved by the precedence below (mapper wins, else preserve a non-`200` already set, else `500`)
4. **Context** — `ProblemDetailsContext` is built (title, detail, extensions, metadata)
5. **Write** — `IProblemDetailsService.TryWriteAsync` writes the response

## 📌 Behavior Notes

### 🎯 Type Matching

- By default, `HandlerFor<TException>()` matches **exact type only** (`ex.GetType() == typeof(TException)`)
- Derived exception types will **NOT** match a base type handler unless you use a filter
- Use `HandlerFor<Exception>(filter)` as a catch-all with a custom predicate
- The non-generic `HandlerFor(filter)` extension defaults to matching `Exception`

### 📊 Status Code Behavior

Status code resolution when a handler runs, in order of precedence:

1. **Mapper wins** — if `SetResponseStatusCode` is configured on the handler, its mapper result is written and **overrides** any status already on the response (for example a value set by `.NET 9`'s `ExceptionHandlerOptions.StatusCodeSelector` or by the exception-handling middleware before invoking the handler).
2. **Preserve non-200** — otherwise, if the response already carries a non-`200` status (for example the `.NET 9` `StatusCodeSelector` result, the middleware's pre-set `500`, or a status set by the caller before direct `IFluentExceptionHandler.Handle()` use), it is left untouched.
3. **Default 500** — otherwise, when the status is still `200` (for example direct `Handle()` use with a fresh `DefaultHttpContext`, or a `StatusCodeSelector` that returned `200`), `500 Internal Server Error` is written.

Status code is set before the `ProblemDetailsContext` is built, so `ProblemDetails.Status` reflects the effective status code.

### 📝 Logging

- By default, this library writes **no log entry** — the ASP.NET Core exception-handling middleware owns diagnostics (it logs an exception on .NET 8/9 and suppresses diagnostics by default on .NET 10+ when `TryHandleAsync` returns `true`).
- Configure opt-in per-handler logging with `LogWith`; it is called only when the handler matches. Because the delegate receives the handler's `ILogger`, message templates emit structured events; the library itself adds no log properties or scopes.
- Logging occurs before status code is set and before context is built, so `HttpContext.Response.StatusCode` read inside `LogWith` is still the pre-resolution value (the middleware's status, or `200` for direct calls).

### 🔄 Fallback Handler

- `AddFallbackHandler()` should typically be registered last
- It matches any exception not handled by previous handlers
- Without a fallback, unmatched exceptions are **not** handled by this library

### 🔗 IFluentExceptionHandler

The `IFluentExceptionHandler` service is registered as a singleton and exposes:

- `Handle(HttpContext httpContext, Exception exception)` — returns a `HandlingResult` with `Handled` flag and optional `ProblemDetailsContext`

This allows the exception handling pipeline to be tested or used outside of ASP.NET Core middleware.

## 🔀 .NET 9 Status Code Selection

On .NET 9, you can use `ExceptionHandlerOptions.StatusCodeSelector` to set status codes before the handler runs:

```csharp
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex switch
    {
        ArgumentException => StatusCodes.Status400BadRequest,
        NotImplementedException => StatusCodes.Status501NotImplemented,
        _ => StatusCodes.Status500InternalServerError
    }
});
```

> If `SetResponseStatusCode` is configured on a handler, it **overrides** the `StatusCodeSelector`. If no mapper is configured, the selector's non-`200` result is preserved by the precedence rule above.
