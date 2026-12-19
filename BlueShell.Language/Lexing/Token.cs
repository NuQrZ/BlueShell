namespace BlueShell.Language.Lexing
{
    public readonly record struct Token(
        TokenKind TokenKind,
        int Start,
        int Length)
    {
        public int End => Start + Length;
    }
}
