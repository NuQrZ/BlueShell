using BlueShell.Language.Lexing;

namespace BlueShell.Language.Syntax
{
    public sealed record ValueNode(Token ValueToken) : ArgumentNode
    {
        public override int Start => ValueToken.Start;

        public override int End => ValueToken.End;
    }
}
