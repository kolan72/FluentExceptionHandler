using Microsoft.AspNetCore.Http;

namespace FluentExceptionHandler
{
	/// <summary>
	/// Builds <see cref="ProblemDetailsContext"/> factories for handled exceptions.
	/// </summary>
	/// <typeparam name="TException">The exception type being handled.</typeparam>
	public class ProblemDetailsContextBuilder<TException> where TException : Exception
	{
		private Action<ProblemDetailsBuilder<TException>>? _problemDetailsConfigurer;
		private readonly List<object> _endpointMetadata = [];

		/// <summary>
		/// Sets the problem details configuration action.
		/// </summary>
		/// <param name="action">The action that configures problem details.</param>
		/// <returns>The current builder instance.</returns>
		public ProblemDetailsContextBuilder<TException> SetProblemDetails(Action<ProblemDetailsBuilder<TException>> action)
		{
			_problemDetailsConfigurer = action;
			return this;
		}

		/// <summary>
		/// Adds endpoint metadata that will be attached to the generated context.
		/// </summary>
		/// <param name="o">The metadata object.</param>
		/// <returns>The current builder instance.</returns>
		public ProblemDetailsContextBuilder<TException> AddEndpointMetadata(object o)
		{
			_endpointMetadata.Add(o);
			return this;
		}

		/// <summary>
		/// Builds the context factory.
		/// </summary>
		/// <returns>A factory delegate that creates <see cref="ProblemDetailsContext"/> instances.</returns>
		internal Func<HttpContext, TException, ProblemDetailsContext> Build()
		{
			return (httpContext, ex) =>
			{
				var pdb = new ProblemDetailsBuilder<TException>(ex, httpContext);
				_problemDetailsConfigurer?.Invoke(pdb);
				var problemDetails = pdb.Build();
				return
					new ProblemDetailsContext
					{
						HttpContext = httpContext,
						Exception = ex,
						ProblemDetails = problemDetails,
						AdditionalMetadata = _endpointMetadata.Any() ? new EndpointMetadataCollection(_endpointMetadata) : null
					};
			};
		}
	}
}
