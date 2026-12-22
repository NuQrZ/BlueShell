using BlueShell.Language.Lexing;

namespace BlueShell.Language.Syntax;

public sealed record RangeNode(
    Token OpeningBracket,
    ValueNode First,
    ValueNode Last,
    Token ClosingBracket)
    : ArgumentNode
{
    public override int Start => OpeningBracket.Start;

    public override int End => ClosingBracket.End;
}