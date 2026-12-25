using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class GlobalExceptionHandlerBuilderTests
	{
		private ILoggerFactory _loggerFactory;

		[SetUp]
		public void SetUp()
		{
			_loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
		}

		[TearDown]
		public void TearDown()
		{
			_loggerFactory?.Dispose();
		}

		[Test]
		public void Should_CreateBuilder_WithLoggerFactory()
		{
			// Act
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Assert
			Assert.That(builder, Is.Not.Null);
			Assert.That(builder, Is.InstanceOf<IGlobalExceptionHandlerBuilder>());
		}

		[Test]
		public void Should_BuildGlobalExceptionHandler()
		{
			// Arrange
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Act
			var handler = builder.Build();

			// Assert
			Assert.That(handler, Is.Not.Null);
			Assert.That(handler, Is.InstanceOf<GlobalExceptionHandler>());
		}

		[Test]
		public void Should_AddFallbackHandler()
		{
			// Arrange
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Act
			var result = builder.AddFallbackHandler();

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.InstanceOf<IGlobalExceptionHandlerBuilder>());
			Assert.That(result, Is.SameAs(builder));
		}

		[Test]
		public void Should_CreateHandlerForSpecificExceptionType()
		{
			// Arrange
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Act
			var handlerBuilder = builder.HandlerFor<ArgumentException>();

			// Assert
			Assert.That(handlerBuilder, Is.Not.Null);
			Assert.That(handlerBuilder, Is.InstanceOf<IExceptionHandlerItemBuilder<ArgumentException>>());
		}

		[Test]
		public void Should_CreateHandlerForSpecificExceptionTypeWithFilter()
		{
			// Arrange
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);
			Func<ArgumentException, bool> filter = ex => ex.ParamName == "test";

			// Act
			var handlerBuilder = builder.HandlerFor(filter);

			// Assert
			Assert.That(handlerBuilder, Is.Not.Null);
			Assert.That(handlerBuilder, Is.InstanceOf<IExceptionHandlerItemBuilder<ArgumentException>>());
		}

		[Test]
		public void Should_ChainMultipleHandlers()
		{
			// Arrange
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Act
			var result = builder
				.HandlerFor<ArgumentException>()
				.SetResponseStatusCode(ex => 400)
				.SetProblemDetailsContext(ctx => { })
				.HandlerFor<InvalidOperationException>()
				.SetResponseStatusCode(ex => 500)
				.SetProblemDetailsContext(ctx => { })
				.AddFallbackHandler()
				.Build();

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result, Is.InstanceOf<GlobalExceptionHandler>());
		}

		[Test]
		public void Should_BuildHandlerWithNoHandlersConfigured()
		{
			// Arrange
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Act
			var handler = builder.Build();

			// Assert
			Assert.That(handler, Is.Not.Null);
		}

		[Test]
		public void Should_NotMutateBuiltHandler_WhenBuilderReusedAfterBuild()
		{
			// Arrange
			var builder = new GlobalExceptionHandlerBuilder(_loggerFactory);
			var handler = builder.Build();

			// Act — reuse the builder after Build()
			builder.AddFallbackHandler();

			var httpContext = new DefaultHttpContext();
			var result = handler.Handle(httpContext, new InvalidOperationException("Test"));

			// Assert — the built handler must be a snapshot, unaffected by later builder mutations
			Assert.That(result.Handled, Is.False);
		}
	}

	[TestFixture]
	public class GlobalExceptionHandlerBuilderExtensionsTests
	{
		private ILoggerFactory _loggerFactory;

		[SetUp]
		public void SetUp()
		{
			_loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
		}

		[TearDown]
		public void TearDown()
		{
			_loggerFactory?.Dispose();
		}

		[Test]
		public void Should_CreateHandlerForBaseException()
		{
			// Arrange
			IGlobalExceptionHandlerBuilder configurator = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Act
			var handlerBuilder = configurator.HandlerFor();

			// Assert
			Assert.That(handlerBuilder, Is.Not.Null);
			Assert.That(handlerBuilder, Is.InstanceOf<IExceptionHandlerItemBuilder<Exception>>());
		}

		[Test]
		public void Should_CreateHandlerForBaseExceptionWithFilter()
		{
			// Arrange
			IGlobalExceptionHandlerBuilder configurator = new GlobalExceptionHandlerBuilder(_loggerFactory);
			Func<Exception, bool> filter = ex => ex.Message.Contains("test");

			// Act
			var handlerBuilder = configurator.HandlerFor(filter);

			// Assert
			Assert.That(handlerBuilder, Is.Not.Null);
			Assert.That(handlerBuilder, Is.InstanceOf<IExceptionHandlerItemBuilder<Exception>>());
		}

		[Test]
		public void Should_CreateHandlerForBaseExceptionWithNullFilter()
		{
			// Arrange
			IGlobalExceptionHandlerBuilder configurator = new GlobalExceptionHandlerBuilder(_loggerFactory);

			// Act
			var handlerBuilder = configurator.HandlerFor(null);

			// Assert
			Assert.That(handlerBuilder, Is.Not.Null);
			Assert.That(handlerBuilder, Is.InstanceOf<IExceptionHandlerItemBuilder<Exception>>());
		}
	}
}
