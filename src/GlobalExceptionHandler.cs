using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Executes configured exception handler items and returns handling results.
	/// </summary>
	public class GlobalExceptionHandler : IFluentExceptionHandler
	{
		private readonly IExceptionHandlerItem[] _exceptionHandlers;

		/// <summary>
		/// Initializes a new instance of the <see cref="GlobalExceptionHandler"/> class.
		/// </summary>
		/// <param name="exceptions">The ordered collection of handler items.</param>
		internal GlobalExceptionHandler(IEnumerable<IExceptionHandlerItem> exceptions)
		{
			_exceptionHandlers = exceptions.ToArray();
		}

		/// <summary>
		/// Attempts to handle an exception using the configured handler items.
		/// </summary>
		/// <param name="httpContext">The current HTTP context.</param>
		/// <param name="exception">The exception to handle.</param>
		/// <returns>A <see cref="HandlingResult"/> describing whether handling succeeded.</returns>
		public HandlingResult Handle(HttpContext httpContext, Exception exception)
		{
			IExceptionHandlerItem? matched = null;
			foreach (var handler in _exceptionHandlers)
			{
				if (handler.CanHandle(exception))
				{
					matched = handler;
					break;
				}
			}

			if (matched == null) return HandlingResult.NotHandled();
			matched.LogException(exception);

			matched.SetResponseStatusCode(exception, httpContext);

			return HandlingResult.Success(matched.GetContext(httpContext, exception));
		}
	}
}
