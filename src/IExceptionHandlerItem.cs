using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Defines behavior for an exception handler item.
	/// </summary>
	internal interface IExceptionHandlerItem
	{
		/// <summary>
		/// Determines whether this handler can process the specified exception.
		/// </summary>
		/// <param name="exception">The exception to test.</param>
		/// <returns><see langword="true"/> if the exception can be handled; otherwise, <see langword="false"/>.</returns>
		bool CanHandle(Exception exception);
		/// <summary>
		/// Builds a problem details context for the specified exception.
		/// </summary>
		/// <param name="httpContext">The current HTTP context.</param>
		/// <param name="exception">The exception being handled.</param>
		/// <returns>A problem details context.</returns>
		ProblemDetailsContext GetContext(HttpContext httpContext, Exception exception);
		/// <summary>
		/// Sets the HTTP response status code for the specified exception.
		/// </summary>
		/// <param name="exception">The exception being handled.</param>
		/// <param name="httpContext">The current HTTP context.</param>
		void SetResponseStatusCode(Exception exception, HttpContext httpContext);
		/// <summary>
		/// Logs the specified exception.
		/// </summary>
		/// <param name="exception">The exception to log.</param>
		void LogException(Exception exception);
	}
}
