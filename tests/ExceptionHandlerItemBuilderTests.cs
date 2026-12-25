using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class ExceptionHandlerItemBuilderTests
	{
		private ILoggerFactory _loggerFactory;
		private GlobalExceptionHandlerBuilder _globalBuilder;

		[SetUp]
		public void SetUp()
		{
			_loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
			_globalBuilder = new GlobalExceptionHandlerBuilder(_loggerFactory);
		}

		[TearDown]
		public void TearDown()
		{
			_loggerFactory?.Dispose();
		}

		[Test]
		public void Should_CreateBuilderWithoutFilter()
		{
			// Act
			var builder = _globalBuilder.HandlerFor<ArgumentException>();

			// Assert
			Assert.That(builder, Is.Not.Null);
			Assert.That(builder, Is.InstanceOf<IExceptionHandlerItemBuilder<ArgumentException>>());
		}

		[Test]
		public void Should_CreateBuilderWithFilter()
		{
			// Arrange
			Func<ArgumentException, bool> filter = ex => ex.ParamName == "test";

			// Act
			var builder = _globalBuilder.HandlerFor(filter);

			// Assert
			Assert.That(builder, Is.Not.Null);
		}

		[Test]
		public void Should_SetResponseStatusCode()
		{
			// Arrange
			var builder = _globalBuilder.HandlerFor<ArgumentException>();
			Func<ArgumentException, int> statusCodeMapper = ex => 400;

			// Act
			var result = builder.SetResponseStatusCode(statusCodeMapper);

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.SameAs(builder));
		}

		[Test]
		public void Should_SetCustomHandler()
		{
			// Arrange
			var builder = _globalBuilder.HandlerFor<ArgumentException>();
			Action<ILogger, ArgumentException> handler = (logger, ex) => logger.LogWarning(ex, "Custom log");

			// Act
			var result = builder.LogWith(handler);

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.SameAs(builder));
		}

		[Test]
		public void Should_SetProblemDetailsContext()
		{
			// Arrange
			var builder = _globalBuilder.HandlerFor<ArgumentException>();

			// Act
			var result = builder.SetProblemDetailsContext(ctx =>
			{
				ctx.AddEndpointMetadata("metadata");
			});

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.InstanceOf<IExceptionHandlerItemBuilder<ArgumentException>>());
			Assert.That(result, Is.SameAs(builder));
		}

		[Test]
		public void Should_ChainMethodCalls()
		{
			// Arrange
			var builder = _globalBuilder.HandlerFor<ArgumentException>();

			// Act
			var result = builder
				.SetResponseStatusCode(ex => 400)
				.LogWith((logger, ex) => logger.LogWarning(ex, "Test"))
				.SetProblemDetailsContext(ctx => ctx.AddEndpointMetadata("metadata"));

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.InstanceOf<IExceptionHandlerItemBuilder<ArgumentException>>());
			Assert.That(result, Is.SameAs(builder));
		}

		[Test]
		public void Should_SetMultipleStatusCodeMappers()
		{
			// Arrange
			var builder = _globalBuilder.HandlerFor<ArgumentException>();

			// Act
			builder.SetResponseStatusCode(ex => 400);
			var result = builder.SetResponseStatusCode(ex => 422);

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.SameAs(builder));
		}

		[Test]
		public void Should_SetHandlerMultipleTimes()
		{
			// Arrange
			var builder = _globalBuilder.HandlerFor<ArgumentException>();

			// Act
			builder.LogWith((logger, ex) => logger.LogError(ex, "First"));
			var result = builder.LogWith((logger, ex) => logger.LogWarning(ex, "Second"));

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.SameAs(builder));
		}

		[Test]
		public void Should_WorkWithBaseExceptionType()
		{
			// Act
			var builder = _globalBuilder.HandlerFor<Exception>();

			// Assert
			Assert.That(builder, Is.Not.Null);
			Assert.That(builder, Is.InstanceOf<IExceptionHandlerItemBuilder<Exception>>());
		}

		[Test]
		public void Should_WorkWithComplexFilter()
		{
			// Arrange
			Func<InvalidOperationException, bool> complexFilter = ex =>
				ex.Message.Contains("error") && ex.InnerException != null;

			// Act
			var builder = _globalBuilder.HandlerFor(complexFilter);

			// Assert
			Assert.That(builder, Is.Not.Null);
		}

		[Test]
		public void Should_ContinueChainWithoutSetProblemDetailsContext()
		{
			// Act — no SetProblemDetailsContext detour required between handlers
			var handler = _globalBuilder
				.HandlerFor<ArgumentException>()
				.SetResponseStatusCode(_ => 400)
				.HandlerFor<InvalidOperationException>()
				.SetResponseStatusCode(_ => 501)
				.AddFallbackHandler()
				.Build();

			var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();

			// Assert
			handler.Handle(httpContext, new ArgumentException("a"));
			Assert.That(httpContext.Response.StatusCode, Is.EqualTo(400));

			httpContext.Response.StatusCode = 200;
			handler.Handle(httpContext, new InvalidOperationException("b"));
			Assert.That(httpContext.Response.StatusCode, Is.EqualTo(501));
		}

		[Test]
		public void Should_AllowFurtherConfigurationAfterSetProblemDetailsContext()
		{
			// Arrange
			var logged = false;

			// Act — LogWith after SetProblemDetailsContext must take effect
			var handler = _globalBuilder
				.HandlerFor<ArgumentException>()
				.SetProblemDetailsContext(ctx => ctx.AddEndpointMetadata("metadata"))
				.LogWith((logger, ex) => logged = true)
				.Build();

			var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
			var result = handler.Handle(httpContext, new ArgumentException("test"));

			// Assert
			Assert.That(result.Handled, Is.True);
			Assert.That(logged, Is.True);
		}

		[Test]
		public void Should_ItemBuilderExposeGlobalBuilderInterface()
		{
			// Act
			var builder = _globalBuilder.HandlerFor<ArgumentException>();

			// Assert
			Assert.That(builder, Is.InstanceOf<IGlobalExceptionHandlerBuilder>());
		}
	}
}
