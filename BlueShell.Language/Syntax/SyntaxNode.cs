namespace BlueShell.Language.Syntax
{
    public abstract record SyntaxNode
    {
        public abstract int Start { get; }
        public abstract int End { get; }
        public int Length => End - Start;
    }
}
