using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class ServiceCollectionExtensionsTests
	{
		[Test]
		public void Should_ReturnSameServiceCollection()
		{
			// Arrange
			var services = new ServiceCollection();

			// Act
			var result = services.AddFluentExceptionHandler(_ => { });

			// Assert
			Assert.That(result, Is.SameAs(services));
		}

		[Test]
		public void Should_RegisterFluentExceptionHandlerAsSingleton()
		{
			// Arrange
			var services = new ServiceCollection();

			// Act
			services.AddFluentExceptionHandler(_ => { });

			// Assert
			Assert.That(
				services,
				Has.Some.Matches<ServiceDescriptor>(descriptor =>
					descriptor.ServiceType == typeof(IFluentExceptionHandler)
					&& descriptor.Lifetime == ServiceLifetime.Singleton
					&& descriptor.ImplementationFactory is not null));
		}

		[Test]
		public void Should_RegisterFluentGlobalExceptionHandler()
		{
			// Arrange
			var services = new ServiceCollection();

			// Act
			services.AddFluentExceptionHandler(_ => { });

			// Assert
			Assert.That(
				services,
				Has.Some.Matches<ServiceDescriptor>(descriptor =>
					descriptor.ServiceType == typeof(IExceptionHandler)
					&& descriptor.ImplementationType == typeof(FluentGlobalExceptionHandler)));
		}

		[Test]
		public void Should_RegisterProblemDetailsServices()
		{
			// Arrange
			var services = new ServiceCollection();

			// Act
			services.AddFluentExceptionHandler(_ => { });

			// Assert
			Assert.That(
				services,
				Has.Some.Matches<ServiceDescriptor>(descriptor =>
					descriptor.ServiceType == typeof(IProblemDetailsService)));
		}

		[Test]
		public void Should_InvokeBuilderConfigurationOnlyOnceWhenResolvingSingleton()
		{
			// Arrange
			var configureCallCount = 0;
			var services = new ServiceCollection();
			services.AddLogging();
			services.AddFluentExceptionHandler(builder =>
			{
				configureCallCount++;
				builder
					.HandlerFor<InvalidOperationException>()
					.SetResponseStatusCode(_ => StatusCodes.Status409Conflict)
					.SetProblemDetailsContext(context => context.SetProblemDetails(problemDetails => problemDetails.SetTitle("Configured title")));
			});

			using var serviceProvider = services.BuildServiceProvider();

			// Act
			var firstHandler = serviceProvider.GetRequiredService<IFluentExceptionHandler>();
			var secondHandler = serviceProvider.GetRequiredService<IFluentExceptionHandler>();

			// Assert
			Assert.That(configureCallCount, Is.EqualTo(1));
			Assert.That(firstHandler, Is.SameAs(secondHandler));
		}

		[Test]
		public void Should_ResolveConfiguredFluentExceptionHandlerFromServiceProvider()
		{
			// Arrange
			var services = new ServiceCollection();
			services.AddLogging();
			services.AddFluentExceptionHandler(builder =>
			{
				builder
					.HandlerFor<InvalidOperationException>()
					.SetResponseStatusCode(_ => StatusCodes.Status409Conflict)
					.SetProblemDetailsContext(context => context.SetProblemDetails(problemDetails => problemDetails.SetTitle("Handled invalid operation")));
			});

			using var serviceProvider = services.BuildServiceProvider();
			var fluentExceptionHandler = serviceProvider.GetRequiredService<IFluentExceptionHandler>();
			var httpContext = new DefaultHttpContext();
			var exception = new InvalidOperationException("boom");

			// Act
			var result = fluentExceptionHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(result.Handled, Is.True);
			Assert.That(httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status409Conflict));
			Assert.That(result.Context, Is.Not.Null);
			Assert.That(result.Context!.ProblemDetails.Title, Is.EqualTo("Handled invalid operation"));
			Assert.That(result.Context.HttpContext, Is.SameAs(httpContext));
		}
	}
}
