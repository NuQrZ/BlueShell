using BlueShell.Language.Lexing;

namespace BlueShell.Language.Parsing;

public sealed record ParseDiagnostic(
    string Message,
    Token ActualToken,
    IReadOnlyList<TokenKind> ExpectedTokens);