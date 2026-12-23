namespace NekiAvatarPatch.Weaving;

public sealed class PatchException : Exception
{
    public PatchException(string message) : base(message)
    {
    }

    private PatchException(string message, string patch, Exception cause) : base(message, cause)
    {
        Patch = patch;
    }

    public string? Patch { get; }

    public static PatchException From(string patch, Exception cause)
    {
        string problem = cause is PatchException
            ? cause.Message
            : $"neki's code has an unknown shape. {cause.Message}";
        return new PatchException($"{patch}: {problem}", patch, cause);
    }
}
