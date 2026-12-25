using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class FallbackExceptionHandlerItemTests
	{
		private TestLogger<FallbackExceptionHandlerItem> _logger;
		private DefaultHttpContext _httpContext;

		[SetUp]
		public void SetUp()
		{
			_logger = new TestLogger<FallbackExceptionHandlerItem>();
			_httpContext = new DefaultHttpContext();
			_httpContext.Request.Path = "/api/test";
			_httpContext.Response.Body = new MemoryStream();
		}

		[Test]
		public void Should_HandleAllExceptions()
		{
			// Arrange
			var handler = new FallbackExceptionHandlerItem(_logger);
			var exception = new InvalidOperationException("Test");

			// Act
			var canHandle = handler.CanHandle(exception);

			// Assert
			Assert.That(canHandle, Is.True);
		}

		[Test]
		public void Should_ReturnDefaultContextWithExceptionDetails()
		{
			// Arrange
			var handler = new FallbackExceptionHandlerItem(_logger);
			var exception = new ArgumentException("Invalid argument");

			// Act
			var context = handler.GetContext(_httpContext, exception);

			// Assert
			Assert.That(context, Is.Not.Null);
			Assert.That(context.HttpContext, Is.EqualTo(_httpContext));
			Assert.That(context.Exception, Is.EqualTo(exception));
			Assert.That(context.ProblemDetails, Is.Not.Null);
			Assert.That(context.ProblemDetails.Type, Is.EqualTo("ArgumentException"));
			Assert.That(context.ProblemDetails.Title, Is.EqualTo("System.ArgumentException"));
			Assert.That(context.ProblemDetails.Detail, Is.EqualTo("Invalid argument"));
			Assert.That(context.ProblemDetails.Instance, Is.EqualTo("/api/test"));
		}

		[Test]
		public void Should_GetDefaultContextWithCorrectExceptionType()
		{
			// Arrange
			var exception = new DivideByZeroException("Cannot divide by zero");

			// Act
			var context = FallbackExceptionHandlerItem.GetDefaultContext(_httpContext, exception);

			// Assert
			Assert.That(context.ProblemDetails.Type, Is.EqualTo("DivideByZeroException"));
			Assert.That(context.ProblemDetails.Title, Is.EqualTo("System.DivideByZeroException"));
		}

		[Test]
		public void Should_ReturnDefaultContextWithResponseStatusCode()
		{
			// Arrange
			var handler = new FallbackExceptionHandlerItem(_logger);
			var exception = new InvalidOperationException("Test");
			_httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

			// Act
			var context = handler.GetContext(_httpContext, exception);

			// Assert — body status must match the response header status
			Assert.That(context.ProblemDetails.Status, Is.EqualTo(StatusCodes.Status503ServiceUnavailable));
		}
	}

}
