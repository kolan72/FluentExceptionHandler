using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Builds <see cref="ProblemDetails"/> for a handled exception.
	/// </summary>
	/// <typeparam name="TException">The exception type being handled.</typeparam>
	public class ProblemDetailsBuilder<TException> where TException : Exception
	{
		private readonly TException _exception;
		private readonly HttpContext _httpContext;

		// Static lambdas avoid closure allocations for default implementations
		private Func<Exception, HttpContext, string> _detailsFactory = static (ex, _) => ex.Message;
		private Func<string> _titleFactory = static () => typeof(TException).FullName!;
		private readonly List<ExtensionHolder> _holders = [];

		/// <summary>
		/// Initializes a new instance of the <see cref="ProblemDetailsBuilder{TException}"/> class.
		/// </summary>
		/// <param name="exception">The exception being handled.</param>
		/// <param name="httpContext">The current HTTP context.</param>
		public ProblemDetailsBuilder(TException exception, HttpContext httpContext)
		{
			_exception = exception ?? throw new ArgumentNullException(nameof(exception));
			_httpContext = httpContext ?? throw new ArgumentNullException(nameof(httpContext));
		}

		/// <summary>
		/// Sets a factory used to produce the problem details title.
		/// </summary>
		/// <param name="titleFactory">The title factory.</param>
		/// <returns>The current builder instance.</returns>
		public ProblemDetailsBuilder<TException> SetTitle(Func<string> titleFactory)
		{
			_titleFactory = titleFactory ?? throw new ArgumentNullException(nameof(titleFactory));
			return this;
		}

		/// <summary>
		/// Sets a fixed title for problem details.
		/// </summary>
		/// <param name="title">The title value.</param>
		/// <returns>The current builder instance.</returns>
		public ProblemDetailsBuilder<TException> SetTitle(string? title) =>
			title is null ? this : SetTitle(() => title);

		/// <summary>
		/// Sets a factory used to produce the problem details detail text.
		/// </summary>
		/// <param name="detailsFactory">The details factory.</param>
		/// <returns>The current builder instance.</returns>
		public ProblemDetailsBuilder<TException> SetDetail(Func<Exception, HttpContext, string> detailsFactory)
		{
			_detailsFactory = detailsFactory ?? throw new ArgumentNullException(nameof(detailsFactory));
			return this;
		}

		/// <summary>
		/// Adds an extension value to problem details.
		/// </summary>
		/// <param name="key">The extension key.</param>
		/// <param name="valueFactory">The extension value factory.</param>
		/// <returns>The current builder instance.</returns>
		public ProblemDetailsBuilder<TException> AddExtension(string key, Func<Exception, object?> valueFactory) =>
			AddExtension(_ => true, key, valueFactory);

		/// <summary>
		/// Adds an extension value to problem details when the condition is met.
		/// </summary>
		/// <param name="condition">A condition that decides whether to include the extension.</param>
		/// <param name="key">The extension key.</param>
		/// <param name="valueFactory">The extension value factory.</param>
		/// <returns>The current builder instance.</returns>
		public ProblemDetailsBuilder<TException> AddExtension(
			Func<Exception, bool> condition,
			string key,
			Func<Exception, object?> valueFactory)
		{
			ArgumentNullException.ThrowIfNull(condition);
			ArgumentNullException.ThrowIfNull(key);
			ArgumentNullException.ThrowIfNull(valueFactory);

			if (condition(_exception))
			{
				_holders.Add(new ExtensionHolder(key, valueFactory));
			}
			return this;
		}

		/// <summary>
		/// Builds the configured <see cref="ProblemDetails"/> instance.
		/// </summary>
		/// <returns>A configured problem details instance.</returns>
		public ProblemDetails Build()
		{
			var result = new ProblemDetails
			{
				Title = _titleFactory(),
				Detail = _detailsFactory(_exception, _httpContext),
				Status = _httpContext.Response.StatusCode,
				Instance = _httpContext.Request.Path,
				Type = _exception.GetType().Name
			};

			// Use for loop instead of foreach to avoid enumerator allocation
			for (var i = 0; i < _holders.Count; i++)
			{
				var holder = _holders[i];
				result.Extensions[holder.Key] = holder.ValueFactory(_exception);
			}

			return result;
		}

		/// <summary>
		/// Stores a deferred problem details extension value.
		/// </summary>
		private sealed class ExtensionHolder(string key, Func<Exception, object?> valueFactory)
		{
			/// <summary>
			/// Gets the extension key.
			/// </summary>
			public string Key { get; } = key;

			/// <summary>
			/// Gets the extension value factory.
			/// </summary>
			public Func<Exception, object?> ValueFactory { get; } = valueFactory;
		}
	}
}
