namespace AnkiTools.Infrastructure.AnkiConnect;

public sealed class AnkiConnectException : InvalidOperationException
{
    public string AnkiError { get; }

    public AnkiConnectException(string error) : base($"AnkiConnect error: {error}")
    {
        AnkiError = error;
    }
}
