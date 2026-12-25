using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Adapts <see cref="IFluentExceptionHandler"/> to ASP.NET Core's <see cref="IExceptionHandler"/> pipeline.
	/// </summary>
	public class FluentGlobalExceptionHandler(
		IProblemDetailsService problemDetailsService,
		IFluentExceptionHandler fluentExceptionHandler
		) : IExceptionHandler
	{
		/// <summary>
		/// Attempts to handle an exception and write problem details to the response.
		/// </summary>
		/// <param name="httpContext">The current HTTP context.</param>
		/// <param name="exception">The exception to handle.</param>
		/// <param name="cancellationToken">A cancellation token.</param>
		/// <returns><see langword="true"/> when the exception was handled; otherwise, <see langword="false"/>.</returns>
		public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
		{
			var res = fluentExceptionHandler.Handle(httpContext, exception);
			if (res.Handled)
			{
				return await problemDetailsService.TryWriteAsync(res.Context!);
			}
			return false;
		}
	}
}
