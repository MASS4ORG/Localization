namespace MASS4.Localization;

/// <summary>Policies for a message argument absent from the supplied values.</summary>
public enum MissingArgumentPolicy
{
    /// <summary>Retains the unresolved literal and emits a diagnostic.</summary>
    PreserveLiteral,

    /// <summary>Emits a diagnostic and throws VariableNotFoundException.</summary>
    Throw,
}

/// <summary>The kind of message authoring or call-site problem.</summary>
public enum MessageDiagnosticKind
{
    /// <summary>The pattern is malformed or uses an unsupported construct.</summary>
    InvalidPattern,

    /// <summary>A required message argument was not supplied.</summary>
    MissingArgument,
}

/// <summary>A message problem independent of engine/editor presentation.</summary>
/// <param name="Kind">The problem category.</param>
/// <param name="Pattern">The authored message pattern.</param>
/// <param name="Argument">The missing argument, when applicable.</param>
/// <param name="Message">The diagnostic description.</param>
public sealed record MessageDiagnostic(MessageDiagnosticKind Kind, string Pattern, string? Argument, string Message);
