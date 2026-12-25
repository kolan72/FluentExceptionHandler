using FluentExceptionHandler;
using FluentExceptionHandler.WebApiSample;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddScoped<IGuessTheNumberService, GuessTheNumberService>();

builder.Services.AddFluentExceptionHandler(config => config
	// Handle InvalidOperationException with custom status code and detailed response
	.HandlerFor<InvalidOperationException>()
		.SetResponseStatusCode(_ => StatusCodes.Status503ServiceUnavailable)
		.LogWith((logger, ex) => logger.LogError(ex, "Invalid operation encountered"))
		.SetProblemDetailsContext(ctx => ctx
			.SetProblemDetails(pdb => pdb
				.SetTitle("Operation Not Allowed")
				.SetDetail((ex, httpContext) => $"Service unavailable on port {httpContext.Connection.LocalPort}: {ex.Message}")
				.AddExtension("stackTrace", ex => ex.StackTrace)
				.AddExtension("timestamp", _ => DateTime.UtcNow.ToString("o")))
			.AddEndpointMetadata("error-type:invalid-operation"))
	// Handle ArgumentException with specific message filter
	.HandlerFor<ArgumentException>(ex => ex.Message.Contains("validation"))
		.SetResponseStatusCode(_ => StatusCodes.Status400BadRequest)
		.LogWith((logger, ex) => logger.LogWarning("Validation error: {Message}", ex.Message))
		.SetProblemDetailsContext(ctx => ctx
			.SetProblemDetails(pdb => pdb
				.SetTitle("Validation Failed")
				.SetDetail((ex, _) => ex.Message))
			.AddEndpointMetadata("error-type:validation"))
	// Generic Exception handler for specific message pattern
	.HandlerFor(ex => ex.Message == "not-found")
		.SetResponseStatusCode(_ => StatusCodes.Status404NotFound)
		.SetProblemDetailsContext(ctx => ctx
			.SetProblemDetails(pdb => pdb.SetTitle("Resource Not Found")))
	// Fallback handler for any unhandled exceptions
	.AddFallbackHandler());

var app = builder.Build();

app.MapGet("/invalid-operation", (IGuessTheNumberService service) =>
{
	service.Guess();
	throw new InvalidOperationException("The requested operation is not valid in the current state");
});

app.MapGet("/validation-error", () =>
{
	throw new ArgumentException("validation failed: parameter 'id' must be positive");
});

app.MapGet("/not-found", () =>
{
	throw new CustomException("not-found");
});

app.MapGet("/unhandled", () =>
{
	throw new NotImplementedException("This feature is not yet implemented");
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Register the exception handler middleware
app.UseExceptionHandler(
#if NET9_0
	new ExceptionHandlerOptions
	{
		StatusCodeSelector = ex => ex switch
		{
			ArgumentException => StatusCodes.Status400BadRequest,
			NotImplementedException => StatusCodes.Status501NotImplemented,
			_ => StatusCodes.Status500InternalServerError
		}
	}
#endif
);

app.Run();
