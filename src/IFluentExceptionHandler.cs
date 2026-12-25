using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Defines the fluent exception handling pipeline contract.
	/// </summary>
	public interface IFluentExceptionHandler
	{
		/// <summary>
		/// Attempts to handle an exception for the current HTTP request.
		/// </summary>
		/// <param name="httpContext">The current HTTP context.</param>
		/// <param name="exception">The exception to handle.</param>
		/// <returns>A result describing whether handling succeeded.</returns>
		HandlingResult Handle(HttpContext httpContext, Exception exception);
	}

	/// <summary>
	/// Represents the result of attempting to handle an exception.
	/// </summary>
	public class HandlingResult
	{
		/// <summary>
		/// Creates a result that indicates the exception was not handled.
		/// </summary>
		/// <returns>A non-handled result.</returns>
		public static HandlingResult NotHandled() => new() { Handled = false };

		/// <summary>
		/// Creates a result that indicates the exception was handled.
		/// </summary>
		/// <param name="context">The generated problem details context.</param>
		/// <returns>A handled result.</returns>
		public static HandlingResult Success(ProblemDetailsContext context) => new() { Handled = true, Context = context };

		/// <summary>
		/// Gets the generated problem details context when handled.
		/// </summary>
		public ProblemDetailsContext? Context { get; private init; }

		/// <summary>
		/// Gets a value indicating whether the exception was handled.
		/// </summary>
		public bool Handled { get; private init; }
	}
}
