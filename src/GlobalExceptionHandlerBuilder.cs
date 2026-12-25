using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Configures and builds a <see cref="GlobalExceptionHandler"/>.
	/// </summary>
	public class GlobalExceptionHandlerBuilder : IGlobalExceptionHandlerBuilder
	{
		private readonly List<IExceptionHandlerItem> _exceptionHandlers = [];

		private readonly ILoggerFactory _loggerFactory;

		/// <summary>
		/// Initializes a new instance of the <see cref="GlobalExceptionHandlerBuilder"/> class.
		/// </summary>
		/// <param name="loggerFactory">The logger factory used to create handler loggers.</param>
		public GlobalExceptionHandlerBuilder(ILoggerFactory loggerFactory)
		{
			_loggerFactory = loggerFactory;
		}

		/// <summary>
		/// Adds a fallback handler that handles any exception.
		/// </summary>
		/// <returns>The current builder instance.</returns>
		public IGlobalExceptionHandlerBuilder AddFallbackHandler()
		{
			var handlerItem = new FallbackExceptionHandlerItem(_loggerFactory.CreateLogger<FallbackExceptionHandlerItem>());
			_exceptionHandlers.Add(handlerItem);
			return this;
		}

		/// <summary>
		/// Builds the configured <see cref="GlobalExceptionHandler"/>.
		/// </summary>
		/// <returns>A configured global exception handler.</returns>
		public GlobalExceptionHandler Build() => new(_exceptionHandlers.ToArray());

		/// <summary>
		/// Adds a typed exception handler configuration.
		/// </summary>
		/// <typeparam name="TException">The exception type to handle.</typeparam>
		/// <param name="errorFilter">Optional filter for matching exceptions.</param>
		/// <returns>A builder for configuring the handler item.</returns>
		public IExceptionHandlerItemBuilder<TException> HandlerFor<TException>(Func<TException, bool>? errorFilter = null) where TException : Exception
		{
			var handlerItem = new ExceptionHandlerItem<TException>(_loggerFactory.CreateLogger<TException>(), errorFilter);
			_exceptionHandlers.Add(handlerItem);
			return new ExceptionHandlerItemBuilder<TException>(handlerItem, this);
		}
	}
}
