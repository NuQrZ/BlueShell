namespace BlueShell.Language.Lexing
{
    public enum TokenKind
    {
        Identifier,
        Flag,
        Integer,
        String,
        UnterminatedString,

        OpenBracket,
        ClosedBracket,
        Comma,
        DotDot,
        Dot,
        Minus,

        Whitespace,
        Unknown,
        EndOfFile
    }
}
