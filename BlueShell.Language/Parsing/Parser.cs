using BlueShell.Language.Lexing;
using BlueShell.Language.Syntax;

namespace BlueShell.Language.Parsing
{
    public sealed class Parser(IReadOnlyList<Token> tokens)
    {
        private int _position;

        private ParseStatus _status = ParseStatus.Valid;

        private ParseDiagnostic? _diagnostic;

        private Token Current => tokens[_position];

        private bool IsAtEnd => Current.TokenKind == TokenKind.EndOfFile;

        private Token Peek(int offset = 1)
        {
            int index = Math.Min(
                _position + offset,
                tokens.Count - 1);

            return tokens[index];
        }
        private Token Advance()
        {
            Token token = Current;

            if (!IsAtEnd)
            {
                _position++;
            }

            return token;
        }
        private void SkipWhiteSpace()
        {
            while (Current.TokenKind == TokenKind.Whitespace)
            {
                Advance();
            }
        }
        private void ReportExpected(params TokenKind[] expected)
        {
            bool isIncomplete =
                IsAtEnd ||
                (Current.TokenKind == TokenKind.UnterminatedString &&
                 expected.Contains(TokenKind.String)) ||

                (Current.TokenKind == TokenKind.Minus &&
                 expected.Contains(TokenKind.Flag) &&
                 Peek().TokenKind == TokenKind.EndOfFile) ||

                (Current.TokenKind == TokenKind.Dot &&
                 expected.Contains(TokenKind.DotDot) &&
                 Peek().TokenKind == TokenKind.EndOfFile);

            _status = isIncomplete
                ? ParseStatus.Incomplete
                : ParseStatus.Invalid;

            _diagnostic = new ParseDiagnostic(
                $"Expected {string.Join(" or ", expected)}, but found {Current.TokenKind}.",
                Current, expected);
        }
        private PartialCollectionNode CreatePartialCollection(Token openingBracket, CollectionForm collectionForm, IReadOnlyList<ValueNode> values)
        {
            int endPosition = _status == ParseStatus.Incomplete
                ? Current.End
                : Current.Start;

            return new PartialCollectionNode(openingBracket, collectionForm, values, endPosition);
        }
        private ValueNode? ParseValue()
        {
            switch (Current.TokenKind)
            {
                case TokenKind.Identifier:
                case TokenKind.Integer:
                case TokenKind.String:
                    return new ValueNode(Advance());

                default:
                    ReportExpected(
                        TokenKind.Identifier,
                        TokenKind.Integer,
                        TokenKind.String);

                    return null;
            }
        }
        private ArgumentNode? ParseRange(Token openingBracket, ValueNode first)
        {
            Advance();

            SkipWhiteSpace();

            ValueNode? last = ParseValue();

            if (last is null)
            {
                return CreatePartialCollection(openingBracket, CollectionForm.Range, [first]);
            }

            SkipWhiteSpace();

            if (Current.TokenKind != TokenKind.ClosedBracket)
            {
                ReportExpected(TokenKind.ClosedBracket);

                return CreatePartialCollection(openingBracket, CollectionForm.Range, [first, last]);
            }

            Token closingBracket = Advance();

            return new RangeNode(
                openingBracket,
                first,
                last,
                closingBracket);
        }
        private ArgumentNode? ParseList(Token openingBracket, ValueNode first)
        {
            List<ValueNode> items = [first];

            while (Current.TokenKind == TokenKind.Comma)
            {
                Advance();

                SkipWhiteSpace();

                ValueNode? item = ParseValue();

                if (item is null)
                {
                    return CreatePartialCollection(openingBracket, CollectionForm.List, [.. items]);
                }

                items.Add(item);

                SkipWhiteSpace();
            }

            if (Current.TokenKind != TokenKind.ClosedBracket)
            {
                ReportExpected(TokenKind.Comma, TokenKind.ClosedBracket);

                return CreatePartialCollection(openingBracket, CollectionForm.List, [.. items]);
            }

            Token closingBracket = Advance();

            return new ListNode(
                openingBracket,
                items,
                closingBracket);
        }
        private ArgumentNode? ParseCollection()
        {
            Token openingBracket = Advance();

            SkipWhiteSpace();

            ValueNode? first = ParseValue();

            if (first is null)
            {
                return CreatePartialCollection(openingBracket, CollectionForm.Undetermined, []);
            }

            SkipWhiteSpace();

            switch (Current.TokenKind)
            {
                case TokenKind.DotDot:
                    return ParseRange(openingBracket, first);
                case TokenKind.Comma:
                case TokenKind.ClosedBracket:
                    return ParseList(openingBracket, first);
                default:
                    ReportExpected(
                        TokenKind.DotDot,
                        TokenKind.Comma,
                        TokenKind.ClosedBracket);

                    return CreatePartialCollection(openingBracket, CollectionForm.Undetermined, [first]); ;
            }
        }
        private ArgumentNode? ParseArgumentNode()
        {
            switch (Current.TokenKind)
            {
                case TokenKind.Flag:
                    return new FlagNode(Advance());

                case TokenKind.Identifier:
                case TokenKind.Integer:
                case TokenKind.String:
                    return ParseValue();

                case TokenKind.OpenBracket:
                    return ParseCollection();

                default:
                    ReportExpected(
                        TokenKind.Flag,
                        TokenKind.Identifier,
                        TokenKind.Integer,
                        TokenKind.String,
                        TokenKind.OpenBracket);

                    return null;
            }
        }
        private CommandNode? ParseCommand()
        {
            SkipWhiteSpace();

            if (Current.TokenKind != TokenKind.Identifier)
            {
                ReportExpected(TokenKind.Identifier);
                return null;
            }

            Token name = Advance();

            List<ArgumentNode> arguments = [];

            while (!IsAtEnd)
            {
                if (Current.TokenKind != TokenKind.Whitespace)
                {
                    ReportExpected(
                        TokenKind.Whitespace,
                        TokenKind.EndOfFile);

                    break;
                }

                SkipWhiteSpace();

                if (IsAtEnd)
                {
                    break;
                }

                ArgumentNode? argumentNode = ParseArgumentNode();

                if (argumentNode is null)
                {
                    break;
                }

                arguments.Add(argumentNode);

                if (_status != ParseStatus.Valid)
                {
                    break;
                }
            }

            return new CommandNode(name, arguments);
        }
        public ParseResult Parse()
        {
            _position = 0;
            _status = ParseStatus.Valid;
            _diagnostic = null;

            CommandNode? command = ParseCommand();

            return new ParseResult(command, _status, _diagnostic);
        }
    }
}
