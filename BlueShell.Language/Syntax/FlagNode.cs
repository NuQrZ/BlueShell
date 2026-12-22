using BlueShell.Language.Lexing;

namespace BlueShell.Language.Syntax
{
    public sealed record FlagNode(Token FlagToken) : ArgumentNode
    {
        public override int Start => FlagToken.Start;

        public override int End => FlagToken.End;
    }
}
