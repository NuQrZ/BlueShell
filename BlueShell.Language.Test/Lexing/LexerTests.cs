using BlueShell.Language.Lexing;
using static BlueShell.Language.Lexing.TokenKind;

namespace BlueShell.Language.Test.Lexing;

public sealed class LexerTests
{
    #region Identifiers

    [Theory]
    [InlineData("Drive")]
    [InlineData("Folder")]
    [InlineData("GetDrives")]
    [InlineData("Command123")]
    [InlineData("_Command")]
    [InlineData("_")]
    [InlineData("a")]
    [InlineData("ABC")]
    [InlineData("My_Command_123")]
    public void Tokenize_Identifier(string input)
    {
        AssertTokens(input, (Identifier, input));
    }

    #endregion

    #region Integers

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("123")]
    [InlineData("000123")]
    [InlineData("2147483647")]
    [InlineData("2147483648")]
    [InlineData("999999999999999999999999")]
    public void Tokenize_Integer(string input)
    {
        AssertTokens(input, (Integer, input));
    }

    #endregion

    #region Flags

    [Theory]
    [InlineData("-Open")]
    [InlineData("-Print")]
    [InlineData("-GetDrives")]
    [InlineData("-Option123")]
    [InlineData("-_Option")]
    [InlineData("-a")]
    public void Tokenize_Flag(string input)
    {
        AssertTokens(input, (Flag, input));
    }

    [Fact]
    public void Tokenize_IncompleteFlag()
    {
        AssertTokens("-", (Minus, "-"));
    }

    [Fact]
    public void Tokenize_FlagStartingWithDigit()
    {
        AssertTokens("-123",
            (Minus, "-"),
            (Integer, "123"));
    }

    #endregion

    #region Strings

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"Hello\"")]
    [InlineData("\"Hello World\"")]
    [InlineData("\"123456\"")]
    [InlineData("\"Hello 123\"")]
    [InlineData("\"C:\\\"")]
    [InlineData("\"C:\\Users\\Luka\"")]
    [InlineData("\"[],-..@#$\"")]
    [InlineData("\"ČćŽžŠšĐđ\"")]
    [InlineData("\"   \"")]
    public void Tokenize_String(string input)
    {
        AssertTokens(input, (TokenKind.String, input));
    }

    [Theory]
    [InlineData("\"")]
    [InlineData("\"Hello")]
    [InlineData("\"Hello World")]
    [InlineData("\"123")]
    [InlineData("\"C:\\")]
    [InlineData("\"[0, 1, 2]")]
    public void Tokenize_UnterminatedString(string input)
    {
        AssertTokens(input, (UnterminatedString, input));
    }

    [Fact]
    public void Tokenize_MultipleStrings()
    {
        AssertTokens("\"Hello\" \"World\"",
            (TokenKind.String, "\"Hello\""),
            (Whitespace, " "),
            (TokenKind.String, "\"World\""));
    }

    [Fact]
    public void Tokenize_AdjacentStringsAndIdentifier()
    {
        AssertTokens("\"Hello 4353 \"fewv\" \"",
            (TokenKind.String, "\"Hello 4353 \""),
            (Identifier, "fewv"),
            (TokenKind.String, "\" \""));
    }

    #endregion

    #region Whitespace

    [Theory]
    [InlineData(" ")]
    [InlineData("    ")]
    [InlineData("\t")]
    [InlineData("\t\t\t")]
    [InlineData(" \t \t ")]
    public void Tokenize_Whitespace(string input)
    {
        AssertTokens(input, (Whitespace, input));
    }

    #endregion

    #region Fixed Tokens

    [Theory]
    [InlineData("[", OpenBracket)]
    [InlineData("]", ClosedBracket)]
    [InlineData(",", Comma)]
    [InlineData("..", DotDot)]
    [InlineData(".", Dot)]
    [InlineData("-", Minus)]
    public void Tokenize_FixedToken(
        string input,
        TokenKind kind)
    {
        AssertTokens(input, (kind, input));
    }

    [Fact]
    public void Tokenize_ThreeDots()
    {
        AssertTokens("...",
            (DotDot, ".."),
            (Dot, "."));
    }

    [Fact]
    public void Tokenize_FourDots()
    {
        AssertTokens("....",
            (DotDot, ".."),
            (DotDot, ".."));
    }

    #endregion

    #region Unknown Characters

    [Theory]
    [InlineData("@")]
    [InlineData("#")]
    [InlineData("$")]
    [InlineData("%")]
    [InlineData("!")]
    [InlineData("?")]
    [InlineData("=")]
    [InlineData("+")]
    [InlineData("č")]
    public void Tokenize_UnknownCharacter(string input)
    {
        AssertTokens(input, (Unknown, input));
    }

    [Fact]
    public void Tokenize_MultipleUnknownCharacters()
    {
        AssertTokens("@#$",
            (Unknown, "@"),
            (Unknown, "#"),
            (Unknown, "$"));
    }

    #endregion

    #region Empty Input

    [Fact]
    public void Tokenize_EmptyInput()
    {
        AssertTokens("");
    }

    #endregion

    #region Complete Commands

    [Fact]
    public void Tokenize_CommandWithoutArguments()
    {
        AssertTokens("Drive",
            (Identifier, "Drive"));
    }

    [Fact]
    public void Tokenize_CommandWithFlags()
    {
        AssertTokens("Drive -GetDrives -Print",
            (Identifier, "Drive"),
            (Whitespace, " "),
            (Flag, "-GetDrives"),
            (Whitespace, " "),
            (Flag, "-Print"));
    }

    [Fact]
    public void Tokenize_CommandWithDrivePath()
    {
        AssertTokens("Drive \"C:\\\" -Open",
            (Identifier, "Drive"),
            (Whitespace, " "),
            (TokenKind.String, "\"C:\\\""),
            (Whitespace, " "),
            (Flag, "-Open"));
    }

    [Fact]
    public void Tokenize_CommandWithSingleIndex()
    {
        AssertTokens("Drive [0] -Open",
            (Identifier, "Drive"),
            (Whitespace, " "),
            (OpenBracket, "["),
            (Integer, "0"),
            (ClosedBracket, "]"),
            (Whitespace, " "),
            (Flag, "-Open"));
    }

    [Fact]
    public void Tokenize_CommandWithIndexList()
    {
        AssertTokens("Drive [0, 1, 2] -Open",
            (Identifier, "Drive"),
            (Whitespace, " "),
            (OpenBracket, "["),
            (Integer, "0"),
            (Comma, ","),
            (Whitespace, " "),
            (Integer, "1"),
            (Comma, ","),
            (Whitespace, " "),
            (Integer, "2"),
            (ClosedBracket, "]"),
            (Whitespace, " "),
            (Flag, "-Open"));
    }

    [Fact]
    public void Tokenize_CommandWithRange()
    {
        AssertTokens("Drive [0..12] -Open",
            (Identifier, "Drive"),
            (Whitespace, " "),
            (OpenBracket, "["),
            (Integer, "0"),
            (DotDot, ".."),
            (Integer, "12"),
            (ClosedBracket, "]"),
            (Whitespace, " "),
            (Flag, "-Open"));
    }

    [Fact]
    public void Tokenize_CommandWithPathList()
    {
        AssertTokens("Drive [\"C:\\\", \"D:\\\"] -Open",
            (Identifier, "Drive"),
            (Whitespace, " "),
            (OpenBracket, "["),
            (TokenKind.String, "\"C:\\\""),
            (Comma, ","),
            (Whitespace, " "),
            (TokenKind.String, "\"D:\\\""),
            (ClosedBracket, "]"),
            (Whitespace, " "),
            (Flag, "-Open"));
    }

    #endregion

    #region Incomplete And Invalid Syntax

    [Fact]
    public void Tokenize_UnclosedBracket()
    {
        AssertTokens("[0, 1",
            (OpenBracket, "["),
            (Integer, "0"),
            (Comma, ","),
            (Whitespace, " "),
            (Integer, "1"));
    }

    [Fact]
    public void Tokenize_IncompleteRange()
    {
        AssertTokens("[0..",
            (OpenBracket, "["),
            (Integer, "0"),
            (DotDot, ".."));
    }

    [Fact]
    public void Tokenize_RangeWithExtraDot()
    {
        AssertTokens("[0...5]",
            (OpenBracket, "["),
            (Integer, "0"),
            (DotDot, ".."),
            (Dot, "."),
            (Integer, "5"),
            (ClosedBracket, "]"));
    }

    [Fact]
    public void Tokenize_RangeWithMissingDot()
    {
        AssertTokens("[0.5]",
            (OpenBracket, "["),
            (Integer, "0"),
            (Dot, "."),
            (Integer, "5"),
            (ClosedBracket, "]"));
    }

    [Fact]
    public void Tokenize_ListWithTrailingComma()
    {
        AssertTokens("[0,]",
            (OpenBracket, "["),
            (Integer, "0"),
            (Comma, ","),
            (ClosedBracket, "]"));
    }

    [Fact]
    public void Tokenize_ListWithMultipleCommas()
    {
        AssertTokens("[0,,1]",
            (OpenBracket, "["),
            (Integer, "0"),
            (Comma, ","),
            (Comma, ","),
            (Integer, "1"),
            (ClosedBracket, "]"));
    }

    [Fact]
    public void Tokenize_EmptyCollection()
    {
        AssertTokens("[]",
            (OpenBracket, "["),
            (ClosedBracket, "]"));
    }

    [Fact]
    public void Tokenize_MixedValueTypes()
    {
        AssertTokens("[0,a]",
            (OpenBracket, "["),
            (Integer, "0"),
            (Comma, ","),
            (Identifier, "a"),
            (ClosedBracket, "]"));
    }

    [Fact]
    public void Tokenize_ArgumentsWithoutWhitespace()
    {
        AssertTokens("\"C:\\\"-Open",
            (TokenKind.String, "\"C:\\\""),
            (Flag, "-Open"));
    }

    #endregion

    #region Lexer State

    [Fact]
    public void Tokenize_CalledTwice_ReturnsSameResult()
    {
        Lexer lexer = new("Drive [0..5] -Open");

        List<Token> first = lexer.Tokenize();
        List<Token> second = lexer.Tokenize();

        Assert.Equal<Token>(first, second);
    }

    #endregion

    #region Helpers

    private static void AssertTokens(
        string source,
        params (TokenKind Kind, string Text)[] expected)
    {
        Lexer lexer = new(source);

        List<Token> actual = lexer.Tokenize();

        Assert.Equal(expected.Length + 1, actual.Count);

        int position = 0;

        for (int i = 0; i < expected.Length; i++)
        {
            Token expectedToken = new(
                expected[i].Kind,
                position,
                expected[i].Text.Length);

            Assert.Equal(expectedToken, actual[i]);

            string actualText = source.Substring(
                actual[i].Start,
                actual[i].Length);

            Assert.Equal(expected[i].Text, actualText);

            position += expected[i].Text.Length;
        }

        Assert.Equal(source.Length, position);

        Assert.Equal(
            new Token(EndOfFile, source.Length, 0),
            actual[^1]);
    }

    #endregion
}