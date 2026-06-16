namespace JobFinder.Application.Common
{
    /// <summary>
    /// Generic operation result so services can return success/failure + errors
    /// without throwing exceptions for expected failure cases (bad credentials, etc.).
    /// </summary>
    public class Result<T>
    {
        public bool Succeeded { get; private set; }
        public T? Data { get; private set; }
        public IReadOnlyList<string> Errors { get; private set; } = Array.Empty<string>();

        public static Result<T> Success(T data) => new()
        {
            Succeeded = true,
            Data = data
        };

        public static Result<T> Failure(params string[] errors) => new()
        {
            Succeeded = false,
            Errors = errors
        };

        public static Result<T> Failure(IEnumerable<string> errors) => new()
        {
            Succeeded = false,
            Errors = errors.ToList()
        };
    }
}
