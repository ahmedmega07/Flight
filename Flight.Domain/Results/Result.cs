namespace Flight.Domain.Results;

public abstract class Result<T>
{
    private Result()
    { }

    public sealed class Success : Result<T>
    {
        public T Data { get; }

        public Success(T data)
        {
            Data = data;
        }
    }

    public sealed class Failure : Result<T>
    {
        public string ErrorMessage { get; }

        public Failure(string errorMessage)
        {
            ErrorMessage = errorMessage;
        }
    }
}