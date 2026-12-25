using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Defines a builder for configuring a typed exception handler item.
	/// Also exposes the global builder operations so chains can continue freely.
	/// </summary>
	/// <typeparam name="TException">The exception type handled by the item.</typeparam>
	public interface IExceptionHandlerItemBuilder<TException> : IGlobalExceptionHandlerBuilder where TException : Exception
	{
		/// <summary>
		/// Sets the status code mapping for the handler.
		/// </summary>
		/// <param name="statusCodeMapper">A delegate that maps exceptions to status codes.</param>
		/// <returns>The current builder instance.</returns>
		IExceptionHandlerItemBuilder<TException> SetResponseStatusCode(Func<TException, int> statusCodeMapper);

		/// <summary>
		/// Sets the logging handler for exceptions.
		/// </summary>
		/// <param name="handler">The logging delegate.</param>
		/// <returns>The current builder instance.</returns>
		IExceptionHandlerItemBuilder<TException> LogWith(Action<ILogger, TException> handler);

		/// <summary>
		/// Configures the problem details context builder; the chain continues on this per-handler builder.
		/// </summary>
		/// <param name="configure">The configuration delegate.</param>
		/// <returns>The current per-handler builder.</returns>
		IExceptionHandlerItemBuilder<TException> SetProblemDetailsContext(Action<ProblemDetailsContextBuilder<TException>> configure);
	}
}
