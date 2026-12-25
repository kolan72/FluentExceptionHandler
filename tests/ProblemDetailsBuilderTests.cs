using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class ProblemDetailsBuilderTests
	{
		private HttpContext _httpContext;
		private TestException _exception;

		[SetUp]
		public void SetUp()
		{
			_httpContext = new DefaultHttpContext();
			_httpContext.Request.Path = "/test-path";
			_httpContext.Response.StatusCode = 400;
			_exception = new TestException("Test error message");
		}

		[Test]
		public void Should_BuildProblemDetailsWithDefaultValues()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder.Build();

			Assert.That(result.Title, Is.EqualTo(typeof(TestException).FullName));
			Assert.That(result.Detail, Is.EqualTo("Test error message"));
			Assert.That(result.Status, Is.EqualTo(400));
			Assert.That(result.Instance, Is.EqualTo("/test-path"));
			Assert.That(result.Type, Is.EqualTo("TestException"));
		}

		[Test]
		public void Should_SetTitleUsingFactory()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.SetTitle(() => "Custom Title")
				.Build();

			Assert.That(result.Title, Is.EqualTo("Custom Title"));
		}

		[Test]
		public void Should_SetTitleUsingString()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.SetTitle("Simple Title")
				.Build();

			Assert.That(result.Title, Is.EqualTo("Simple Title"));
		}

		[Test]
		public void Should_IgnoreNullTitleAndUseDefault()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.SetTitle((string?)null)
				.Build();

			Assert.That(result.Title, Is.EqualTo(typeof(TestException).FullName));
		}

		[Test]
		public void Should_SetDetailUsingFactory()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.SetDetail((ex, ctx) => $"Error on {ctx.Request.Path}: {ex.Message}")
				.Build();

			Assert.That(result.Detail, Is.EqualTo("Error on /test-path: Test error message"));
		}

		[Test]
		public void Should_AddExtensionWithDefaultCondition()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.AddExtension("customKey", ex => "customValue")
				.Build();

			Assert.That(result.Extensions.ContainsKey("customKey"), Is.True);
			Assert.That(result.Extensions["customKey"], Is.EqualTo("customValue"));
		}

		[Test]
		public void Should_AddExtensionWhenConditionIsTrue()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.AddExtension(ex => true, "key1", ex => 123)
				.Build();

			Assert.That(result.Extensions.ContainsKey("key1"), Is.True);
			Assert.That(result.Extensions["key1"], Is.EqualTo(123));
		}

		[Test]
		public void Should_NotAddExtensionWhenConditionIsFalse()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.AddExtension(ex => false, "key2", ex => "value")
				.Build();

			Assert.That(result.Extensions.ContainsKey("key2"), Is.False);
		}

		[Test]
		public void Should_AddMultipleExtensions()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.AddExtension("key1", ex => "value1")
				.AddExtension("key2", ex => 42)
				.AddExtension("key3", ex => new { Property = "test" })
				.Build();

			Assert.That(result.Extensions.Count, Is.EqualTo(3));
			Assert.That(result.Extensions["key1"], Is.EqualTo("value1"));
			Assert.That(result.Extensions["key2"], Is.EqualTo(42));
			Assert.That(result.Extensions.ContainsKey("key3"), Is.True);
		}

		[Test]
		public void Should_AddExtensionWithNullValue()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.AddExtension("nullKey", ex => null)
				.Build();

			Assert.That(result.Extensions.ContainsKey("nullKey"), Is.True);
			Assert.That(result.Extensions["nullKey"], Is.Null);
		}

		[Test]
		public void Should_SupportFluentChaining()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.SetTitle("Chained Title")
				.SetDetail((ex, ctx) => "Chained Detail")
				.AddExtension("ext1", ex => "val1")
				.AddExtension("ext2", ex => "val2")
				.Build();

			Assert.That(result.Title, Is.EqualTo("Chained Title"));
			Assert.That(result.Detail, Is.EqualTo("Chained Detail"));
			Assert.That(result.Extensions.Count, Is.EqualTo(2));
		}

		[Test]
		public void Should_UseExceptionMessageAsDefaultDetail()
		{
			var customException = new TestException("Specific error");
			var builder = new ProblemDetailsBuilder<TestException>(customException, _httpContext);

			var result = builder.Build();

			Assert.That(result.Detail, Is.EqualTo("Specific error"));
		}

		[Test]
		public void Should_UseHttpContextStatusCodeInProblemDetails()
		{
			_httpContext.Response.StatusCode = 500;
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder.Build();

			Assert.That(result.Status, Is.EqualTo(500));
		}

		[Test]
		public void Should_UseHttpContextRequestPathAsInstance()
		{
			_httpContext.Request.Path = "/api/users/123";
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder.Build();

			Assert.That(result.Instance, Is.EqualTo("/api/users/123"));
		}

		[Test]
		public void Should_SetTypeToExceptionTypeName()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder.Build();

			Assert.That(result.Type, Is.EqualTo("TestException"));
		}

		[Test]
		public void Should_AllowOverwritingTitleMultipleTimes()
		{
			var builder = new ProblemDetailsBuilder<TestException>(_exception, _httpContext);

			var result = builder
				.SetTitle("First Title")
				.SetTitle("Second Title")
				.SetTitle(() => "Final Title")
				.Build();

			Assert.That(result.Title, Is.EqualTo("Final Title"));
		}

#pragma warning disable RCS1194 // Implement exception constructors
#pragma warning disable S3871 // Exception types should be "public"
		private class TestException : Exception
#pragma warning restore S3871 // Exception types should be "public"
#pragma warning restore RCS1194 // Implement exception constructors
		{
			public TestException(string message) : base(message) { }
		}
	}
}
