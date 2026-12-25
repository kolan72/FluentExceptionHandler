namespace FluentExceptionHandler.WebApiSample;

public interface IGuessTheNumberService
{
	int Guess();
}

public sealed class GuessTheNumberService : IGuessTheNumberService
{
	public int Guess() => Random.Shared.Next(1, 101);
}
