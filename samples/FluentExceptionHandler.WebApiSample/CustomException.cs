namespace FluentExceptionHandler.WebApiSample
{
#pragma warning disable RCS1194 // Implement exception constructors
	public class CustomException : Exception
#pragma warning restore RCS1194 // Implement exception constructors
	{
		public CustomException(string message) : base(message) { }
	}
}
