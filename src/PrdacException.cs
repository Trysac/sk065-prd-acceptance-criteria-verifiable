namespace Trysac.PrdAcceptanceCriteriaVerifiable;

/// <summary>Base error of the library; every failure carries a stable machine-readable code.</summary>
public class PrdacException : Exception
{
    /// <summary>Creates an error with the generic code <c>error</c>.</summary>
    public PrdacException()
        : this("error", "prdac error")
    {
    }

    /// <summary>Creates an error with the generic code <c>error</c>.</summary>
    /// <param name="message">The error message.</param>
    public PrdacException(string message)
        : this("error", message)
    {
    }

    /// <summary>Creates an error with the generic code <c>error</c> and a cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The cause.</param>
    public PrdacException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = "error";
    }

    /// <summary>Creates an error with a stable code.</summary>
    /// <param name="code">Machine-readable code such as <c>usage</c>, <c>empty_input</c>, <c>input_too_large</c> or <c>no_stories</c>.</param>
    /// <param name="message">The error message (never more than 200 characters of input).</param>
    public PrdacException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>Gets the stable machine-readable code.</summary>
    public string Code { get; }
}
