using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Represents the fallback exception handler item that handles any exception not handled by other items.
	/// </summary>
	public class FallbackExceptionHandlerItem : ExceptionHandlerItem<Exception>
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="FallbackExceptionHandlerItem"/> class.
		/// </summary>
		/// <param name="logger">The logger used by the fallback handler.</param>
		public FallbackExceptionHandlerItem(ILogger<FallbackExceptionHandlerItem> logger) : base(logger, ExceptionHandlerDefaults.ExceptionFilter) { }

		/// <summary>
		/// Creates the default <see cref="ProblemDetailsContext"/> for an exception.
		/// </summary>
		/// <param name="context">The current HTTP context.</param>
		/// <param name="exception">The exception being handled.</param>
		/// <returns>A default problem details context instance.</returns>
		internal static ProblemDetailsContext GetDefaultContext(HttpContext context, Exception exception)
		{
			var exceptionType = exception.GetType();

			return new ProblemDetailsContext
			{
				HttpContext = context,
				Exception = exception,
				ProblemDetails = new ProblemDetails
				{
					Type = exceptionType.Name,
					Title = exceptionType.FullName,
					Detail = exception.Message,
					Status = context.Response.StatusCode,
					Instance = context.Request.Path
				}
			};
		}
	}

}
