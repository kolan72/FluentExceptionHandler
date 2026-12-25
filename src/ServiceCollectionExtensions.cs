using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Provides dependency injection registration extensions for fluent exception handling.
	/// </summary>
	public static class ServiceCollectionExtensions
	{
		/// <summary>
		/// Registers fluent exception handling services and configures the global handler builder.
		/// </summary>
		/// <param name="services">The service collection.</param>
		/// <param name="configureBuilder">The global exception handler configuration action.</param>
		/// <returns>The updated service collection.</returns>
		public static IServiceCollection AddFluentExceptionHandler(this IServiceCollection services, Action<GlobalExceptionHandlerBuilder> configureBuilder)
		{
			services.AddSingleton<IFluentExceptionHandler>(sp =>
			{
				var lf = sp.GetRequiredService<ILoggerFactory>();
				var builder = new GlobalExceptionHandlerBuilder(lf);
				configureBuilder(builder);
				return builder.Build();
			});
			services.AddExceptionHandler<FluentGlobalExceptionHandler>();
			services.AddProblemDetails();
			return services;
		}
	}
}
