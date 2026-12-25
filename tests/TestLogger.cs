using Microsoft.Extensions.Logging;

namespace FluentExceptionHandler.Tests
{
	public class TestLogger : ILogger
	{
		public LogLevel? LastLogLevel { get; private set; }
		public string? LastMessage { get; private set; }
		public Exception? LastException { get; private set; }

		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => throw new NotImplementedException();

		public bool IsEnabled(LogLevel logLevel) => true;
		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		{
			LastLogLevel = logLevel;
			LastException = exception;
			LastMessage = formatter(state, exception);
		}
	}

	public class TestLogger<T> : TestLogger, ILogger<T>
	{
	}
}