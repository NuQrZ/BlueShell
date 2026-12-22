using BlueShell.Language.Syntax;

namespace BlueShell.Language.Parsing;

public sealed record ParseResult(
    CommandNode? Command,
    ParseStatus Status,
    ParseDiagnostic? Diagnostic);