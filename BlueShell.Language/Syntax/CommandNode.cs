using BlueShell.Language.Lexing;

namespace BlueShell.Language.Syntax;

public sealed record CommandNode(
    Token NameToken,
    IReadOnlyList<ArgumentNode> Arguments)
    : SyntaxNode
{
    public override int Start => NameToken.Start;

    public override int End => Arguments.Count > 0
        ? Arguments[^1].End
        : NameToken.End;
}