using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Represents a typed exception handler item with status code, logging, and problem details behavior.
	/// </summary>
	/// <typeparam name="TException">The exception type handled by this item.</typeparam>
	public class ExceptionHandlerItem<TException> : IExceptionHandlerItem where TException : Exception
	{
		private readonly Func<Exception, bool> _errorFilter;
		private static readonly bool IsBaseType = typeof(TException) == typeof(Exception);

		/// <summary>
		/// Initializes a new instance of the <see cref="ExceptionHandlerItem{TException}"/> class.
		/// </summary>
		/// <param name="logger">The logger used by this handler item.</param>
		/// <param name="errorFilter">Optional additional filter for exceptions of <typeparamref name="TException"/>.</param>
		public ExceptionHandlerItem(ILogger logger, Func<TException, bool>? errorFilter = null)
		{
			if (IsBaseType)
			{
				if (errorFilter is null)
					_errorFilter = ExceptionHandlerDefaults.ExceptionFilter;
				else
					_errorFilter = ex => errorFilter((TException)ex);
			}
			else if (errorFilter is null)
			{
				_errorFilter = ex => ex.GetType() == typeof(TException);
			}
			else
			{
				_errorFilter = ex => ex.GetType() == typeof(TException) && errorFilter((TException)ex);
			}

			Logger = logger;
		}

		/// <summary>
		/// Gets or sets the mapping delegate used to convert an exception to an HTTP status code.
		/// </summary>
		public Func<TException, int>? StatusCodeMapper { get; internal set; }

		/// <summary>
		/// Gets or sets the delegate used to log handled exceptions.
		/// Set to <see langword="null"/> to suppress library-side logging; the ASP.NET Core
		/// exception-handling middleware owns diagnostics (it logs 'Unhandled exception occurred'
		/// on .NET 8/9 and suppresses them by default on .NET 10+ when TryHandleAsync returns true).
		/// </summary>
		public Action<ILogger, TException>? ErrorLoggingHandler { get; internal set; }

		/// <summary>
		/// Gets or sets the delegate used to build the <see cref="ProblemDetailsContext"/> for the exception.
		/// </summary>
		public Func<HttpContext, TException, ProblemDetailsContext> ContextFactory { get; internal set; } = FallbackExceptionHandlerItem.GetDefaultContext;

		/// <summary>
		/// Sets the HTTP response status code for the specified exception using the following precedence:
		/// a configured status code mapper wins; otherwise an already-set non-200 status (e.g. from
		/// .NET 9's <c>StatusCodeSelector</c> or the middleware) is preserved;
		/// otherwise 500 is written (fresh/direct usage where the status is still 200).
		/// </summary>
		/// <param name="exception">The exception being handled.</param>
		/// <param name="httpContext">The current HTTP context.</param>
		public void SetResponseStatusCode(Exception exception, HttpContext httpContext)
		{
			if (StatusCodeMapper is { } map)
				httpContext.Response.StatusCode = map((TException)exception);
			else if (httpContext.Response.StatusCode == StatusCodes.Status200OK)
				httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
		}

		/// <summary>
		/// Builds a <see cref="ProblemDetailsContext"/> for the handled exception.
		/// </summary>
		/// <param name="httpContext">The current HTTP context.</param>
		/// <param name="exception">The exception being handled.</param>
		/// <returns>The generated problem details context.</returns>
		public ProblemDetailsContext GetContext(HttpContext httpContext, Exception exception)
		{
			return ContextFactory(httpContext, (TException)exception);
		}

		/// <summary>
		/// Determines whether this item can handle the specified exception.
		/// </summary>
		/// <param name="exception">The exception to test.</param>
		/// <returns><see langword="true"/> if this item can handle the exception; otherwise, <see langword="false"/>. Returns <see langword="false"/> when <paramref name="exception"/> is <see langword="null"/>.</returns>
		public bool CanHandle(Exception exception) => exception is not null && _errorFilter(exception);

		/// <summary>
		/// Logs the specified exception using the configured logging handler, if any.
		/// </summary>
		/// <param name="exception">The exception to log.</param>
		public void LogException(Exception exception) =>
			ErrorLoggingHandler?.Invoke(Logger, (TException)exception);

		/// <summary>
		/// Gets the logger associated with this handler item.
		/// </summary>
		internal ILogger Logger { get; }

	}
}
