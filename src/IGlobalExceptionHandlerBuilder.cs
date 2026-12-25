namespace FluentExceptionHandler
{
	/// <summary>
	/// Defines a builder that can configure handlers and produce a <see cref="GlobalExceptionHandler"/>.
	/// </summary>
	public interface IGlobalExceptionHandlerBuilder
	{
		/// <summary>
		/// Adds a typed exception handler configuration.
		/// </summary>
		/// <typeparam name="TException">The exception type to handle.</typeparam>
		/// <param name="errorFilter">Optional filter for matching exceptions.</param>
		/// <returns>A builder for configuring the handler item.</returns>
		IExceptionHandlerItemBuilder<TException> HandlerFor<TException>(Func<TException, bool>? errorFilter = null)
			where TException : Exception;

		/// <summary>
		/// Adds a fallback handler for unmatched exceptions.
		/// </summary>
		/// <returns>The current builder instance.</returns>
		IGlobalExceptionHandlerBuilder AddFallbackHandler();

		/// <summary>
		/// Builds a configured global exception handler.
		/// </summary>
		/// <returns>A configured global exception handler.</returns>
		GlobalExceptionHandler Build();
	}

	/// <summary>
	/// Provides convenience extensions for global exception handler configuration.
	/// </summary>
	public static class GlobalExceptionHandlerBuilderExtensions
	{
		/// <summary>
		/// Adds an <see cref="Exception"/> handler configuration.
		/// </summary>
		/// <param name="builder">The global builder.</param>
		/// <param name="errorFilter">Optional filter for matching exceptions.</param>
		/// <returns>A builder for configuring the handler item.</returns>
		public static IExceptionHandlerItemBuilder<Exception> HandlerFor(
			this IGlobalExceptionHandlerBuilder builder,
			Func<Exception, bool>? errorFilter = null)
		{
			return builder.HandlerFor(errorFilter);
		}
	}
}
