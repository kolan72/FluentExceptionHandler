using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Builds configuration for a typed exception handler item.
	/// </summary>
	/// <typeparam name="TException">The exception type handled by this item.</typeparam>
	public class ExceptionHandlerItemBuilder<TException> : IExceptionHandlerItemBuilder<TException> where TException : Exception
	{
		private readonly ExceptionHandlerItem<TException> _handlerItem;
		private readonly GlobalExceptionHandlerBuilder _globalBuilder;

		/// <summary>
		/// Initializes a new instance of the <see cref="ExceptionHandlerItemBuilder{TException}"/> class.
		/// </summary>
		/// <param name="handlerItem">The handler item to configure.</param>
		/// <param name="globalBuilder">The parent global builder.</param>
		internal ExceptionHandlerItemBuilder(ExceptionHandlerItem<TException> handlerItem, GlobalExceptionHandlerBuilder globalBuilder)
		{
			_handlerItem = handlerItem;
			_globalBuilder = globalBuilder;
		}

		/// <summary>
		/// Sets the response status code mapping delegate for this handler item.
		/// </summary>
		/// <param name="statusCodeMapper">A delegate that maps an exception to an HTTP status code.</param>
		/// <returns>The current builder instance.</returns>
		public IExceptionHandlerItemBuilder<TException> SetResponseStatusCode(Func<TException, int> statusCodeMapper)
		{
			_handlerItem.StatusCodeMapper = statusCodeMapper;
			return this;
		}

		/// <summary>
		/// Configures problem details context creation for this handler item; the chain continues
		/// on this per-handler builder.
		/// </summary>
		/// <param name="configure">The configuration delegate.</param>
		/// <returns>The current per-handler builder.</returns>
		public IExceptionHandlerItemBuilder<TException> SetProblemDetailsContext(Action<ProblemDetailsContextBuilder<TException>> configure)
		{
			var builder = new ProblemDetailsContextBuilder<TException>();
			configure(builder);
			_handlerItem.ContextFactory = builder.Build();
			return this;
		}

		/// <summary>
		/// Sets the exception logging delegate for this handler item.
		/// </summary>
		/// <param name="handler">The logging delegate.</param>
		/// <returns>The current builder instance.</returns>
		public IExceptionHandlerItemBuilder<TException> LogWith(Action<ILogger, TException> handler)
		{
			_handlerItem.ErrorLoggingHandler = handler;
			return this;
		}

		/// <summary>
		/// Adds a typed exception handler configuration on the parent global builder.
		/// </summary>
		/// <typeparam name="THandlerException">The exception type to handle.</typeparam>
		/// <param name="errorFilter">Optional filter for matching exceptions.</param>
		/// <returns>A builder for configuring the handler item.</returns>
		public IExceptionHandlerItemBuilder<THandlerException> HandlerFor<THandlerException>(Func<THandlerException, bool>? errorFilter = null)
			where THandlerException : Exception
			=> _globalBuilder.HandlerFor<THandlerException>(errorFilter);

		/// <summary>
		/// Adds a fallback handler on the parent global builder.
		/// </summary>
		/// <returns>The parent global builder.</returns>
		public IGlobalExceptionHandlerBuilder AddFallbackHandler() => _globalBuilder.AddFallbackHandler();

		/// <summary>
		/// Builds the configured global exception handler.
		/// </summary>
		/// <returns>A configured global exception handler.</returns>
		public GlobalExceptionHandler Build() => _globalBuilder.Build();
	}
}
