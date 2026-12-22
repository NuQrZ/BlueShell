using BlueShell.Language.Lexing;

namespace BlueShell.Language.Syntax;

public sealed record ListNode(
    Token OpeningBracket,
    IReadOnlyList<ValueNode> Items,
    Token ClosingBracket)
    : ArgumentNode
{
    public override int Start => OpeningBracket.Start;

    public override int End => ClosingBracket.End;
}