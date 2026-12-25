using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler.Tests
{
	[TestFixture]
	public class ProblemDetailsContextBuilderTests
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
		public void Should_BuildContextWithDefaultProblemDetails()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>();
			var factory = builder.Build();

			var result = factory(_httpContext, _exception);

			Assert.That(result, Is.Not.Null);
			Assert.That(result.HttpContext, Is.SameAs(_httpContext));
			Assert.That(result.Exception, Is.SameAs(_exception));
			Assert.That(result.ProblemDetails, Is.Not.Null);
			Assert.That(result.ProblemDetails.Detail, Is.EqualTo("Test error message"));
		}

		[Test]
		public void Should_ApplyProblemDetailsConfigurer()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>()
				.SetProblemDetails(pdb => pdb.SetTitle("Custom Title"));

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.ProblemDetails.Title, Is.EqualTo("Custom Title"));
		}

		[Test]
		public void Should_ApplyComplexProblemDetailsConfiguration()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>()
				.SetProblemDetails(pdb => pdb
					.SetTitle("Error Occurred")
					.SetDetail((ex, ctx) => $"Path: {ctx.Request.Path}, Error: {ex.Message}")
					.AddExtension("errorCode", ex => 1001));

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.ProblemDetails.Title, Is.EqualTo("Error Occurred"));
			Assert.That(result.ProblemDetails.Detail, Is.EqualTo("Path: /test-path, Error: Test error message"));
			Assert.That(result.ProblemDetails.Extensions["errorCode"], Is.EqualTo(1001));
		}

		[Test]
		public void Should_BuildContextWithoutConfigurerWhenNotSet()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>();
			var factory = builder.Build();

			var result = factory(_httpContext, _exception);

			Assert.That(result.ProblemDetails.Title, Is.EqualTo(typeof(TestException).FullName));
			Assert.That(result.ProblemDetails.Detail, Is.EqualTo("Test error message"));
		}

		[Test]
		public void Should_AddSingleEndpointMetadata()
		{
			var metadata = new TestMetadata { Value = "test" };
			var builder = new ProblemDetailsContextBuilder<TestException>()
				.AddEndpointMetadata(metadata);

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.AdditionalMetadata, Is.Not.Null);
			Assert.That(result.AdditionalMetadata, Contains.Item(metadata));
		}

		[Test]
		public void Should_AddMultipleEndpointMetadata()
		{
			var metadata1 = new TestMetadata { Value = "test1" };
			var metadata2 = new TestMetadata { Value = "test2" };
			var metadata3 = "string metadata";

			var builder = new ProblemDetailsContextBuilder<TestException>()
				.AddEndpointMetadata(metadata1)
				.AddEndpointMetadata(metadata2)
				.AddEndpointMetadata(metadata3);

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.AdditionalMetadata, Is.Not.Null);
			Assert.That(result.AdditionalMetadata.Count, Is.EqualTo(3));
			Assert.That(result.AdditionalMetadata, Contains.Item(metadata1));
			Assert.That(result.AdditionalMetadata, Contains.Item(metadata2));
			Assert.That(result.AdditionalMetadata, Contains.Item(metadata3));
		}

		[Test]
		public void Should_ReturnNullAdditionalMetadataWhenNoMetadataAdded()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>();
			var factory = builder.Build();

			var result = factory(_httpContext, _exception);

			Assert.That(result.AdditionalMetadata, Is.Null);
		}

		[Test]
		public void Should_SupportFluentChaining()
		{
			var metadata = new TestMetadata { Value = "test" };

			var builder = new ProblemDetailsContextBuilder<TestException>()
				.SetProblemDetails(pdb => pdb.SetTitle("Chained"))
				.AddEndpointMetadata(metadata)
				.AddEndpointMetadata("another");

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.ProblemDetails.Title, Is.EqualTo("Chained"));
			Assert.That(result.AdditionalMetadata, Is.Not.Null);
			Assert.That(result.AdditionalMetadata.Count, Is.EqualTo(2));
		}

		[Test]
		public void Should_OverwriteProblemDetailsConfigurerWhenSetMultipleTimes()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>()
				.SetProblemDetails(pdb => pdb.SetTitle("First"))
				.SetProblemDetails(pdb => pdb.SetTitle("Second"));

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.ProblemDetails.Title, Is.EqualTo("Second"));
		}

		[Test]
		public void Should_BuildFactoryThatCanBeCalledMultipleTimes()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>()
				.SetProblemDetails(pdb => pdb.SetTitle("Title"));

			var factory = builder.Build();

			var result1 = factory(_httpContext, _exception);
			var result2 = factory(_httpContext, _exception);

			Assert.That(result1, Is.Not.Null);
			Assert.That(result2, Is.Not.Null);
			Assert.That(result1, Is.Not.SameAs(result2));
			Assert.That(result1.ProblemDetails, Is.Not.SameAs(result2.ProblemDetails));
		}

		[Test]
		public void Should_UseProvidedHttpContextInFactory()
		{
			var customContext = new DefaultHttpContext();
			customContext.Request.Path = "/custom-path";
			customContext.Response.StatusCode = 500;

			var builder = new ProblemDetailsContextBuilder<TestException>();
			var factory = builder.Build();

			var result = factory(customContext, _exception);

			Assert.That(result.HttpContext, Is.SameAs(customContext));
			Assert.That(result.ProblemDetails.Instance, Is.EqualTo("/custom-path"));
			Assert.That(result.ProblemDetails.Status, Is.EqualTo(500));
		}

		[Test]
		public void Should_UseProvidedExceptionInFactory()
		{
			var customException = new TestException("Custom error");

			var builder = new ProblemDetailsContextBuilder<TestException>();
			var factory = builder.Build();

			var result = factory(_httpContext, customException);

			Assert.That(result.Exception, Is.SameAs(customException));
			Assert.That(result.ProblemDetails.Detail, Is.EqualTo("Custom error"));
		}

		[Test]
		public void Should_PreserveMetadataOrderWhenAdded()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>()
				.AddEndpointMetadata("first")
				.AddEndpointMetadata("second")
				.AddEndpointMetadata("third");

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.AdditionalMetadata, Is.Not.Null);
			var metadataList = result.AdditionalMetadata.ToList();
			Assert.That(metadataList[0], Is.EqualTo("first"));
			Assert.That(metadataList[1], Is.EqualTo("second"));
			Assert.That(metadataList[2], Is.EqualTo("third"));
		}

		[Test]
		public void Should_AllowNullMetadataObjects()
		{
			var builder = new ProblemDetailsContextBuilder<TestException>()
				.AddEndpointMetadata(null!);

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.AdditionalMetadata, Is.Not.Null);
			Assert.That(result.AdditionalMetadata.Count, Is.EqualTo(1));
			Assert.That(result.AdditionalMetadata[0], Is.Null);
		}

		[Test]
		public void Should_CombineProblemDetailsConfigurationAndMetadata()
		{
			var metadata = new TestMetadata { Value = "combined" };

			var builder = new ProblemDetailsContextBuilder<TestException>()
				.SetProblemDetails(pdb => pdb
					.SetTitle("Combined Test")
					.AddExtension("key", ex => "value"))
				.AddEndpointMetadata(metadata);

			var factory = builder.Build();
			var result = factory(_httpContext, _exception);

			Assert.That(result.ProblemDetails.Title, Is.EqualTo("Combined Test"));
			Assert.That(result.ProblemDetails.Extensions["key"], Is.EqualTo("value"));
			Assert.That(result.AdditionalMetadata, Is.Not.Null);
			Assert.That(result.AdditionalMetadata, Contains.Item(metadata));
		}

#pragma warning disable RCS1194 // Implement exception constructors
#pragma warning disable S3871 // Exception types should be "public"
		private class TestException : Exception
#pragma warning restore S3871 // Exception types should be "public"
#pragma warning restore RCS1194 // Implement exception constructors
		{
			public TestException(string message) : base(message) { }
		}

		private class TestMetadata
		{
			public string Value { get; set; } = string.Empty;
		}
	}
}
