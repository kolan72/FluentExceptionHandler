using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class FluentGlobalExceptionHandlerTests
	{
		private class TestProblemDetailsService : IProblemDetailsService
		{
			public bool WriteAsyncCalled { get; private set; }
			public ProblemDetailsContext? LastContext { get; private set; }
			public bool ShouldReturnTrue { get; set; } = true;

			public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
			{
				WriteAsyncCalled = true;
				LastContext = context;
				return new ValueTask<bool>(ShouldReturnTrue);
			}

			public ValueTask WriteAsync(ProblemDetailsContext context) => throw new NotImplementedException();
		}

		private class TestFluentExceptionHandler : IFluentExceptionHandler
		{
			public HandlingResult ResultToReturn { get; set; } = HandlingResult.NotHandled();

			public HandlingResult Handle(HttpContext httpContext, Exception exception)
			{
				return ResultToReturn;
			}
		}

		private static HttpContext CreateTestHttpContext()
		{
			var context = new DefaultHttpContext();
			context.Response.Body = new MemoryStream();
			return context;
		}

		[Test]
		public async Task Should_ReturnTrue_WhenExceptionIsHandledAndProblemDetailsWritten()
		{
			// Arrange
			var problemDetailsService = new TestProblemDetailsService { ShouldReturnTrue = true };
			var fluentHandler = new TestFluentExceptionHandler
			{
				ResultToReturn = HandlingResult.Success(new ProblemDetailsContext
				{
					HttpContext = CreateTestHttpContext(),
					ProblemDetails = new ProblemDetails()
				})
			};
			var handler = new FluentGlobalExceptionHandler(problemDetailsService, fluentHandler);
			var httpContext = CreateTestHttpContext();
			var exception = new InvalidOperationException();

			// Act
			var result = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

			// Assert
			Assert.That(result, Is.True);
		}

		[Test]
		public async Task Should_ReturnFalse_WhenExceptionIsNotHandled()
		{
			// Arrange
			var problemDetailsService = new TestProblemDetailsService();
			var fluentHandler = new TestFluentExceptionHandler
			{
				ResultToReturn = HandlingResult.NotHandled()
			};
			var handler = new FluentGlobalExceptionHandler(problemDetailsService, fluentHandler);
			var httpContext = CreateTestHttpContext();
			var exception = new InvalidOperationException();

			// Act
			var result = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

			// Assert
			Assert.That(result, Is.False);
		}

		[Test]
		public async Task Should_CallProblemDetailsServiceTryWriteAsync_WhenExceptionIsHandled()
		{
			// Arrange
			var problemDetailsService = new TestProblemDetailsService();
			var testContext = new ProblemDetailsContext
			{
				HttpContext = CreateTestHttpContext(),
				ProblemDetails = new ProblemDetails()
			};
			var fluentHandler = new TestFluentExceptionHandler
			{
				ResultToReturn = HandlingResult.Success(testContext)
			};
			var handler = new FluentGlobalExceptionHandler(problemDetailsService, fluentHandler);
			var httpContext = CreateTestHttpContext();
			var exception = new InvalidOperationException();

			// Act
			await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

			// Assert
			Assert.That(problemDetailsService.WriteAsyncCalled, Is.True);
		}

		[Test]
		public async Task Should_NotCallProblemDetailsServiceTryWriteAsync_WhenExceptionIsNotHandled()
		{
			// Arrange
			var problemDetailsService = new TestProblemDetailsService();
			var fluentHandler = new TestFluentExceptionHandler
			{
				ResultToReturn = HandlingResult.NotHandled()
			};
			var handler = new FluentGlobalExceptionHandler(problemDetailsService, fluentHandler);
			var httpContext = CreateTestHttpContext();
			var exception = new InvalidOperationException();

			// Act
			await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

			// Assert
			Assert.That(problemDetailsService.WriteAsyncCalled, Is.False);
		}

		[Test]
		public async Task Should_PassCorrectProblemDetailsContext_ToProblemDetailsService()
		{
			// Arrange
			var problemDetailsService = new TestProblemDetailsService();
			var testContext = new ProblemDetailsContext
			{
				HttpContext = CreateTestHttpContext(),
				ProblemDetails = new ProblemDetails { Title = "Test Problem" }
			};
			var fluentHandler = new TestFluentExceptionHandler
			{
				ResultToReturn = HandlingResult.Success(testContext)
			};
			var handler = new FluentGlobalExceptionHandler(problemDetailsService, fluentHandler);
			var httpContext = CreateTestHttpContext();
			var exception = new InvalidOperationException();

			// Act
			await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

			// Assert
			Assert.That(problemDetailsService.LastContext, Is.SameAs(testContext));
		}

		[Test]
		public async Task Should_ReturnFalse_WhenProblemDetailsServiceReturnsFalse()
		{
			// Arrange
			var problemDetailsService = new TestProblemDetailsService { ShouldReturnTrue = false };
			var fluentHandler = new TestFluentExceptionHandler
			{
				ResultToReturn = HandlingResult.Success(new ProblemDetailsContext
				{
					HttpContext = CreateTestHttpContext(),
					ProblemDetails = new ProblemDetails()
				})
			};
			var handler = new FluentGlobalExceptionHandler(problemDetailsService, fluentHandler);
			var httpContext = CreateTestHttpContext();
			var exception = new InvalidOperationException();

			// Act
			var result = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

			// Assert
			Assert.That(result, Is.False);
		}

		[Test]
		public async Task Should_HandleMultipleConsecutiveCalls()
		{
			// Arrange
			var problemDetailsService = new TestProblemDetailsService();
			var fluentHandler = new TestFluentExceptionHandler
			{
				ResultToReturn = HandlingResult.Success(new ProblemDetailsContext
				{
					HttpContext = CreateTestHttpContext(),
					ProblemDetails = new ProblemDetails()
				})
			};
			var handler = new FluentGlobalExceptionHandler(problemDetailsService, fluentHandler);
			var httpContext = CreateTestHttpContext();
			var exception = new InvalidOperationException();

			// Act
			var result1 = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);
			var result2 = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

			// Assert
			Assert.That(result1, Is.True);
			Assert.That(result2, Is.True);
		}
	}
}
