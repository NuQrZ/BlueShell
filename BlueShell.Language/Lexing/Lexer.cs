namespace BlueShell.Language.Lexing
{
    public sealed class Lexer(string source)
    {
        private int _position;
        private bool IsAtEnd => _position >= source.Length;

        private char Current => IsAtEnd
            ? '\0'
            : source[_position];

        private void Advance() => _position++;
        private char Peek(int offset = 1)
        {
            int index = _position + offset;

            return index >= 0 && index < source.Length
                ? source[index]
                : '\0';
        }
        private static bool IsIdentifierStart(char c)
        {
            return char.IsAsciiLetter(c) || c == '_';
        }
        private static bool IsIdentifierPart(char c)
        {
            return char.IsAsciiLetterOrDigit(c) || c == '_';
        }
        private static bool IsStringQuote(char c)
        {
            return c == '"';
        }
        private Token ReadIdentifier()
        {
            int start = _position;

            while (!IsAtEnd && IsIdentifierPart(Current))
            {
                Advance();
            }

            return new Token(
                TokenKind.Identifier,
                start,
                _position - start);
        }
        private Token ReadWhiteSpace()
        {
            int start = _position;

            while (!IsAtEnd && Current is ' ' or '\t')
            {
                Advance();
            }

            return new Token(
                TokenKind.Whitespace,
                start,
                _position - start);
        }
        private Token ReadInteger()
        {
            int start = _position;

            while (!IsAtEnd && char.IsAsciiDigit(Current))
            {
                Advance();
            }

            return new Token(
                TokenKind.Integer,
                start,
                _position - start);
        }
        private Token ReadFlag()
        {
            int start = _position;

            Advance();

            while (!IsAtEnd && IsIdentifierPart(Current))
            {
                Advance();
            }

            return new Token(
                TokenKind.Flag,
                start,
                _position - start);
        }
        private Token ReadString()
        {
            int start = _position;

            Advance();

            while (!IsAtEnd && !IsStringQuote(Current))
            {
                Advance();
            }

            bool isTerminated = !IsAtEnd;

            if (isTerminated)
            {
                Advance();
            }

            return new Token(
                isTerminated
                    ? TokenKind.String
                    : TokenKind.UnterminatedString,
                start,
                _position - start);
        }

        private Token ReadFixedToken(TokenKind kind, int length = 1)
        {
            int start = _position;

            _position += length;

            return new Token(kind, start, length);
        }
        private Token ReadToken()
        {
            if (IsIdentifierStart(Current))
            {
                return ReadIdentifier();
            }

            if (char.IsAsciiDigit(Current))
            {
                return ReadInteger();
            }

            if (Current == '-' && IsIdentifierStart(Peek()))
            {
                return ReadFlag();
            }

            if (IsStringQuote(Current))
            {
                return ReadString();
            }

            if (Current is ' ' or '\t')
            {
                return ReadWhiteSpace();
            }

            return Current switch
            {
                '[' => ReadFixedToken(TokenKind.OpenBracket),
                ']' => ReadFixedToken(TokenKind.ClosedBracket),
                ',' => ReadFixedToken(TokenKind.Comma),

                '.' when Peek() == '.' =>
                    ReadFixedToken(TokenKind.DotDot, 2),

                '.' => ReadFixedToken(TokenKind.Dot),
                '-' => ReadFixedToken(TokenKind.Minus),

                _ => ReadFixedToken(TokenKind.Unknown)
            };
        }

        public List<Token> Tokenize()
        {
            _position = 0;

            List<Token> tokens = [];

            while (!IsAtEnd)
            {
                tokens.Add(ReadToken());
            }

            tokens.Add(new Token(
                TokenKind.EndOfFile,
                _position,
                0));

            return tokens;
        }
    }
}
