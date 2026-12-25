using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class GlobalExceptionHandlerTests
	{
		private class TestExceptionHandlerItem : IExceptionHandlerItem
		{
			public bool CanHandleResult { get; set; }
			public required ProblemDetailsContext ContextToReturn { get; set; }
			public int CanHandleCallCount { get; private set; }
			public int LogExceptionCallCount { get; private set; }
			public int SetResponseStatusCodeCallCount { get; private set; }
			public int GetContextCallCount { get; private set; }

			public bool CanHandle(Exception exception)
			{
				CanHandleCallCount++;
				return CanHandleResult;
			}

			public ProblemDetailsContext GetContext(HttpContext httpContext, Exception exception)
			{
				GetContextCallCount++;
				return ContextToReturn;
			}

			public void SetResponseStatusCode(Exception exception, HttpContext httpContext)
			{
				SetResponseStatusCodeCallCount++;
			}

			public void LogException(Exception exception)
			{
				LogExceptionCallCount++;
			}
		}

		[Test]
		public void Should_ReturnNotHandled_WhenNoHandlerCanHandleException()
		{
			// Arrange
			var handler1 = new TestExceptionHandlerItem { CanHandleResult = false, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handler2 = new TestExceptionHandlerItem { CanHandleResult = false, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handlers = new List<IExceptionHandlerItem> { handler1, handler2 };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			var result = globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(result.Handled, Is.False);
			Assert.That(result.Context, Is.Null);
		}

		[Test]
		public void Should_ReturnSuccess_WhenHandlerCanHandleException()
		{
			// Arrange
			var expectedContext = new ProblemDetailsContext
			{
				HttpContext = new DefaultHttpContext(),
				ProblemDetails = new ProblemDetails()
			};
			var handler = new TestExceptionHandlerItem
			{
				CanHandleResult = true,
				ContextToReturn = expectedContext
			};
			var handlers = new List<IExceptionHandlerItem> { handler };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			var result = globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(result.Handled, Is.True);
			Assert.That(result.Context, Is.EqualTo(expectedContext));
		}

		[Test]
		public void Should_CallLogException_WhenHandlerCanHandleException()
		{
			// Arrange
			var handler = new TestExceptionHandlerItem
			{
				CanHandleResult = true,
				ContextToReturn = new ProblemDetailsContext(){ HttpContext = new DefaultHttpContext() }
			};
			var handlers = new List<IExceptionHandlerItem> { handler };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(handler.LogExceptionCallCount, Is.EqualTo(1));
		}

		[Test]
		public void Should_CallSetResponseStatusCode_WhenHandlerCanHandleException()
		{
			// Arrange
			var handler = new TestExceptionHandlerItem
			{
				CanHandleResult = true,
				ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() }
			};
			var handlers = new List<IExceptionHandlerItem> { handler };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(handler.SetResponseStatusCodeCallCount, Is.EqualTo(1));
		}

		[Test]
		public void Should_CallGetContext_WhenHandlerCanHandleException()
		{
			// Arrange
			var handler = new TestExceptionHandlerItem
			{
				CanHandleResult = true,
				ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() }
			};
			var handlers = new List<IExceptionHandlerItem> { handler };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(handler.GetContextCallCount, Is.EqualTo(1));
		}

		[Test]
		public void Should_UseFirstMatchingHandler_WhenMultipleHandlersCanHandleException()
		{
			// Arrange
			var firstContext = new ProblemDetailsContext
			{
				HttpContext = new DefaultHttpContext(),
				ProblemDetails = new ProblemDetails { Title = "First" }
			};
			var secondContext = new ProblemDetailsContext
			{
				HttpContext = new DefaultHttpContext(),
				ProblemDetails = new ProblemDetails { Title = "Second" }
			};
			var handler1 = new TestExceptionHandlerItem
			{
				CanHandleResult = true,
				ContextToReturn = firstContext
			};
			var handler2 = new TestExceptionHandlerItem
			{
				CanHandleResult = true,
				ContextToReturn = secondContext
			};
			var handlers = new List<IExceptionHandlerItem> { handler1, handler2 };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			var result = globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(result.Context, Is.EqualTo(firstContext));
			Assert.That(handler1.GetContextCallCount, Is.EqualTo(1));
			Assert.That(handler2.GetContextCallCount, Is.EqualTo(0));
		}

		[Test]
		public void Should_NotCallLogException_WhenNoHandlerCanHandleException()
		{
			// Arrange
			var handler = new TestExceptionHandlerItem { CanHandleResult = false, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handlers = new List<IExceptionHandlerItem> { handler };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(handler.LogExceptionCallCount, Is.EqualTo(0));
		}

		[Test]
		public void Should_NotCallSetResponseStatusCode_WhenNoHandlerCanHandleException()
		{
			// Arrange
			var handler = new TestExceptionHandlerItem { CanHandleResult = false, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handlers = new List<IExceptionHandlerItem> { handler };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(handler.SetResponseStatusCodeCallCount, Is.EqualTo(0));
		}

		[Test]
		public void Should_NotCallGetContext_WhenNoHandlerCanHandleException()
		{
			// Arrange
			var handler = new TestExceptionHandlerItem { CanHandleResult = false, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handlers = new List<IExceptionHandlerItem> { handler };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(handler.GetContextCallCount, Is.EqualTo(0));
		}

		[Test]
		public void Should_HandleEmptyHandlersList()
		{
			// Arrange
			var handlers = new List<IExceptionHandlerItem>();
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			var result = globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(result.Handled, Is.False);
			Assert.That(result.Context, Is.Null);
		}

		[Test]
		public void Should_CallCanHandleOnAllHandlers_UntilMatchFound()
		{
			// Arrange
			var handler1 = new TestExceptionHandlerItem { CanHandleResult = false, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handler2 = new TestExceptionHandlerItem { CanHandleResult = false, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handler3 = new TestExceptionHandlerItem
			{
				CanHandleResult = true,
				ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() }
			};
			var handler4 = new TestExceptionHandlerItem { CanHandleResult = true, ContextToReturn = new ProblemDetailsContext() { HttpContext = new DefaultHttpContext() } };
			var handlers = new List<IExceptionHandlerItem> { handler1, handler2, handler3, handler4 };
			var globalHandler = new GlobalExceptionHandler(handlers);
			var httpContext = new DefaultHttpContext();
			var exception = new Exception("Test exception");

			// Act
			globalHandler.Handle(httpContext, exception);

			// Assert
			Assert.That(handler1.CanHandleCallCount, Is.EqualTo(1));
			Assert.That(handler2.CanHandleCallCount, Is.EqualTo(1));
			Assert.That(handler3.CanHandleCallCount, Is.EqualTo(1));
			Assert.That(handler4.CanHandleCallCount, Is.EqualTo(0));
		}
	}
}
