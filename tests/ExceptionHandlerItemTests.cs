using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class ExceptionHandlerItemTests
	{
		private TestLogger _logger;
		private DefaultHttpContext _httpContext;

		[SetUp]
		public void SetUp()
		{
			_logger = new TestLogger();
			_httpContext = new DefaultHttpContext();
			_httpContext.Request.Path = "/test-path";
			_httpContext.Response.Body = new MemoryStream();
		}

		[Test]
		public void Should_HandleExactExceptionTypeWhenNoFilterProvided()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger);
			var exception = new ArgumentException("Test");

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.True);
		}

		[Test]
		public void Should_NotHandleDerivedExceptionTypeWhenNoFilterProvided()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger);
#pragma warning disable S3928 // Parameter names used into ArgumentException constructors should match an existing one 
			var exception = new ArgumentNullException("Test");
#pragma warning restore S3928 // Parameter names used into ArgumentException constructors should match an existing one 

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.False);
		}

		[Test]
		public void Should_NotHandleDerivedExceptionTypeWhenCustomFilterProvided()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger, _ => true);
#pragma warning disable S3928 // Parameter names used into ArgumentException constructors should match an existing one 
			var exception = new ArgumentNullException("Test");
#pragma warning restore S3928 // Parameter names used into ArgumentException constructors should match an existing one 

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.False);
		}

		[Test]
		public void Should_ReturnFalse_WhenExceptionIsNull()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger);

			// Act
			var canHandle = handler.CanHandle(null!);

			// Assert
			Assert.That(canHandle, Is.False);
		}

		[Test]
		public void Should_NotInvokeFilter_WhenExceptionIsNull()
		{
			// Arrange
			var filterInvoked = false;
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger, _ =>
			{
				filterInvoked = true;
				return true;
			});

			// Act
			var canHandle = handler.CanHandle(null!);

			// Assert
			Assert.That(canHandle, Is.False);
			Assert.That(filterInvoked, Is.False);
		}

		[Test]
		public void Should_NotHandleDifferentExceptionTypeWhenNoFilterProvided()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger);
			var exception = new InvalidOperationException("Test");

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.False);
		}

		[Test]
		public void Should_HandleExceptionWhenCustomFilterReturnsTrue()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(
				_logger,
				ex => ex.Message.Contains("specific"));
			var exception = new ArgumentException("specific message");

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.True);
		}

		[Test]
		public void Should_NotHandleExceptionWhenCustomFilterReturnsFalse()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(
				_logger,
				ex => ex.Message.Contains("specific"));
			var exception = new ArgumentException("other message");

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.False);
		}

		[Test]
		public void Should_HandleAnyExceptionTypeWhenGenericTypeIsException()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<Exception>(
				_logger,
				ex => ex.Message.Contains("test"));
			var exception = new InvalidOperationException("test message");

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.True);
		}

		[Test]
		public void Should_SetStatusCodeTo500ByDefault()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<Exception>(_logger);
			var exception = new Exception("Test");

			// Act
			handler.SetResponseStatusCode(exception, _httpContext);

			// Assert
			Assert.That(_httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
		}

		[Test]
		public void Should_SetCustomStatusCodeWhenStatusCodeMapperProvided()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger)
			{
				StatusCodeMapper = ex => StatusCodes.Status400BadRequest
			};
			var exception = new ArgumentException("Test");

			// Act
			handler.SetResponseStatusCode(exception, _httpContext);

			// Assert
			Assert.That(_httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
		}

		[Test]
		public void Should_PreserveExistingStatusCode_WhenNoMapperConfigured()
		{
			// Arrange — simulates a status pre-set by middleware (e.g. StatusCodeSelector) or a caller
			var handler = new ExceptionHandlerItem<Exception>(_logger);
			var exception = new Exception("Test");
			_httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;

			// Act
			handler.SetResponseStatusCode(exception, _httpContext);

			// Assert
			Assert.That(_httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
		}

		[Test]
		public void Should_OverrideExistingStatusCode_WhenMapperConfigured()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger)
			{
				StatusCodeMapper = ex => StatusCodes.Status422UnprocessableEntity
			};
			var exception = new ArgumentException("Test");
			_httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;

			// Act
			handler.SetResponseStatusCode(exception, _httpContext);

			// Assert
			Assert.That(_httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status422UnprocessableEntity));
		}

		[Test]
		public void Should_NotLogException_WhenNoLoggingHandlerConfigured()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<Exception>(_logger);
			var exception = new Exception("Test exception");

			// Act
			handler.LogException(exception);

			// Assert — no logging should occur when ErrorLoggingHandler is null.
			// The ASP.NET Core exception-handling middleware owns diagnostics;
			// library-side logging is opt-in via LogWith.
			Assert.That(_logger.LastLogLevel, Is.Null);
			Assert.That(_logger.LastException, Is.Null);
			Assert.That(_logger.LastMessage, Is.Null);
		}

		[Test]
		public void Should_LogExceptionWithCustomHandler()
		{
			// Arrange
			var customLogMessage = string.Empty;
			var handler = new ExceptionHandlerItem<ArgumentException>(_logger)
			{
				ErrorLoggingHandler = (logger, ex) => customLogMessage = $"Custom: {ex.Message}"
			};
			var exception = new ArgumentException("Test exception");

			// Act
			handler.LogException(exception);

			// Assert
			Assert.That(customLogMessage, Is.EqualTo("Custom: Test exception"));
		}

		[Test]
		public void Should_ReturnDefaultContextWhenNoCustomContextFactoryProvided()
		{
			// Arrange
			var handler = new ExceptionHandlerItem<Exception>(_logger);
			var exception = new Exception("Test exception");

			// Act
			var context = handler.GetContext(_httpContext, exception);

			// Assert
			Assert.That(context, Is.Not.Null);
			Assert.That(context.HttpContext, Is.EqualTo(_httpContext));
			Assert.That(context.Exception, Is.EqualTo(exception));
		}

		[Test]
		public void Should_ReturnCustomContextWhenCustomContextFactoryProvided()
		{
			// Arrange
			var customContext = new ProblemDetailsContext
			{
				ProblemDetails = new ProblemDetails { Title = "Custom Title" },
				HttpContext = _httpContext
			};
			var handler = new ExceptionHandlerItem<Exception>(_logger)
			{
				ContextFactory = (ctx, ex) => customContext
			};
			var exception = new Exception("Test exception");

			// Act
			var context = handler.GetContext(_httpContext, exception);

			// Assert
			Assert.That(context, Is.EqualTo(customContext));
			Assert.That(context.ProblemDetails.Title, Is.EqualTo("Custom Title"));
		}
	}
}
