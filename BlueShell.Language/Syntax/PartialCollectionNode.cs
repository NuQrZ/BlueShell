using BlueShell.Language.Lexing;

namespace BlueShell.Language.Syntax
{
    public sealed record PartialCollectionNode(
        Token OpeningBracket,
        CollectionForm Form,
        IReadOnlyList<ValueNode> Values,
        int EndPosition) : ArgumentNode
    {
        public override int Start => OpeningBracket.Start;
        public override int End => EndPosition;
    }
}
