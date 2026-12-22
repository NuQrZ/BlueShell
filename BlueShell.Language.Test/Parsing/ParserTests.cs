using BlueShell.Language.Lexing;
using BlueShell.Language.Parsing;
using BlueShell.Language.Syntax;

namespace BlueShell.Language.Test.Parsing;

public sealed class ParserTests
{
    #region Valid Commands

    [Theory]
    [InlineData("Drive", 0)]
    [InlineData("Drive ", 0)]
    [InlineData("  Drive  ", 0)]
    [InlineData("Drive -GetDrives", 1)]
    [InlineData("Drive -GetDrives -Print", 2)]
    [InlineData("Drive \"C:\\\" -Open", 2)]
    [InlineData("Drive [0]", 1)]
    [InlineData("Drive [0, 1, 2] -Open", 2)]
    [InlineData("Drive [0..5] -Open", 2)]
    [InlineData("Drive [0 .. 5] -Open", 2)]
    [InlineData("Drive [ 0, 1, 2 ]", 1)]
    [InlineData("Drive [\"C:\\\", \"D:\\\"] -Open", 2)]
    [InlineData("Drive [0, a] -Open", 2)]
    [InlineData("Drive\t-GetDrives", 1)]
    [InlineData("UnknownCommand -UnknownFlag", 1)]
    public void Parse_ValidCommand(
        string input,
        int argumentCount)
    {
        ParseResult result = Parse(input);

        Assert.Equal(ParseStatus.Valid, result.Status);
        Assert.Null(result.Diagnostic);

        CommandNode command =
            Assert.IsType<CommandNode>(result.Command);

        Assert.Equal(argumentCount, command.Arguments.Count);
    }

    #endregion

    #region Incomplete Commands

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Drive -")]
    [InlineData("Drive \"")]
    [InlineData("Drive \"Hello")]
    [InlineData("Drive [")]
    [InlineData("Drive [0")]
    [InlineData("Drive [0.")]
    [InlineData("Drive [0..")]
    [InlineData("Drive [0..5")]
    [InlineData("Drive [0,")]
    [InlineData("Drive [0, 1")]
    [InlineData("Drive [\"C:\\")]
    [InlineData("Drive [0] -")]
    [InlineData("Drive -GetDrives -")]
    public void Parse_IncompleteCommand(string input)
    {
        ParseResult result = Parse(input);

        Assert.Equal(ParseStatus.Incomplete, result.Status);
        Assert.NotNull(result.Diagnostic);
    }

    [Theory]
    [InlineData("Drive [", CollectionForm.Undetermined, 0)]
    [InlineData("Drive [0", CollectionForm.Undetermined, 1)]
    [InlineData("Drive [0.", CollectionForm.Undetermined, 1)]
    [InlineData("Drive [0,", CollectionForm.List, 1)]
    [InlineData("Drive [0, 1,", CollectionForm.List, 2)]
    [InlineData("Drive [0, 1, 2", CollectionForm.List, 3)]
    [InlineData("Drive [0..", CollectionForm.Range, 1)]
    [InlineData("Drive [0..5", CollectionForm.Range, 2)]
    public void Parse_PartialCollection(
        string input,
        CollectionForm expectedForm,
        int expectedValueCount)
    {
        ParseResult result = Parse(input);

        Assert.Equal(ParseStatus.Incomplete, result.Status);
        Assert.NotNull(result.Diagnostic);

        CommandNode command =
            Assert.IsType<CommandNode>(result.Command);

        PartialCollectionNode collection =
            Assert.IsType<PartialCollectionNode>(
                Assert.Single(command.Arguments));

        Assert.Equal(expectedForm, collection.Form);
        Assert.Equal(expectedValueCount, collection.Values.Count);
        Assert.Equal(6, collection.Start);
        Assert.Equal(input.Length, collection.End);
    }

    #endregion

    #region Invalid Commands

    [Theory]
    [InlineData("123 Drive")]
    [InlineData("-Open")]
    [InlineData("Drive @")]
    [InlineData("Drive\"Hello\"")]
    [InlineData("Drive[0]")]
    [InlineData("Drive []")]
    [InlineData("Drive [0,]")]
    [InlineData("Drive [0,,1]")]
    [InlineData("Drive [0.5]")]
    [InlineData("Drive [0...5]")]
    [InlineData("Drive [0....5]")]
    [InlineData("Drive [0..]")]
    [InlineData("Drive [..5]")]
    [InlineData("Drive [0..5, 6]")]
    [InlineData("Drive [0, 1..5]")]
    [InlineData("Drive [0, 1 2]")]
    [InlineData("Drive [0 1]")]
    [InlineData("Drive [0]]")]
    [InlineData("Drive [[0]]")]
    [InlineData("Drive [-Open]")]
    [InlineData("Drive -123")]
    public void Parse_InvalidCommand(string input)
    {
        ParseResult result = Parse(input);

        Assert.Equal(ParseStatus.Invalid, result.Status);
        Assert.NotNull(result.Diagnostic);
    }

    #endregion

    #region AST Structure

    [Fact]
    public void Parse_CommandName()
    {
        const string input = "Drive";

        CommandNode command = ParseValid(input);

        Assert.Equal("Drive", GetText(input, command.NameToken));
        Assert.Empty(command.Arguments);
        Assert.Equal(0, command.Start);
        Assert.Equal(5, command.End);
    }

    [Fact]
    public void Parse_FlagNode()
    {
        const string input = "Drive -Open";

        CommandNode command = ParseValid(input);

        FlagNode flag = Assert.IsType<FlagNode>(
            Assert.Single(command.Arguments));

        Assert.Equal("-Open", GetText(input, flag.FlagToken));
        Assert.Equal(6, flag.Start);
        Assert.Equal(11, flag.End);
    }

    [Fact]
    public void Parse_IntegerValueNode()
    {
        const string input = "Drive 123";

        CommandNode command = ParseValid(input);

        ValueNode value = Assert.IsType<ValueNode>(
            Assert.Single(command.Arguments));

        Assert.Equal(TokenKind.Integer, value.ValueToken.TokenKind);
        Assert.Equal("123", GetText(input, value.ValueToken));
    }

    [Fact]
    public void Parse_StringValueNode()
    {
        const string input = "Drive \"C:\\\"";

        CommandNode command = ParseValid(input);

        ValueNode value = Assert.IsType<ValueNode>(
            Assert.Single(command.Arguments));

        Assert.Equal(TokenKind.String, value.ValueToken.TokenKind);
        Assert.Equal("\"C:\\\"", GetText(input, value.ValueToken));
    }

    [Fact]
    public void Parse_SingleElementList()
    {
        const string input = "Drive [0]";

        CommandNode command = ParseValid(input);

        ListNode list = Assert.IsType<ListNode>(
            Assert.Single(command.Arguments));

        ValueNode item = Assert.Single(list.Items);

        Assert.Equal("0", GetText(input, item.ValueToken));
    }

    [Fact]
    public void Parse_MultipleElementList()
    {
        const string input = "Drive [ 0, 1, 2 ]";

        CommandNode command = ParseValid(input);

        ListNode list = Assert.IsType<ListNode>(
            Assert.Single(command.Arguments));

        Assert.Equal(3, list.Items.Count);

        Assert.Equal("0", GetText(input, list.Items[0].ValueToken));
        Assert.Equal("1", GetText(input, list.Items[1].ValueToken));
        Assert.Equal("2", GetText(input, list.Items[2].ValueToken));

        Assert.Equal(6, list.Start);
        Assert.Equal(17, list.End);
        Assert.Equal(11, list.Length);
    }

    [Fact]
    public void Parse_StringList()
    {
        const string input = "Drive [\"C:\\\", \"D:\\\"]";

        CommandNode command = ParseValid(input);

        ListNode list = Assert.IsType<ListNode>(
            Assert.Single(command.Arguments));

        Assert.Equal(2, list.Items.Count);

        Assert.Equal(
            "\"C:\\\"",
            GetText(input, list.Items[0].ValueToken));

        Assert.Equal(
            "\"D:\\\"",
            GetText(input, list.Items[1].ValueToken));
    }

    [Fact]
    public void Parse_RangeNode()
    {
        const string input = "Drive [0..5]";

        CommandNode command = ParseValid(input);

        RangeNode range = Assert.IsType<RangeNode>(
            Assert.Single(command.Arguments));

        Assert.Equal("0", GetText(input, range.First.ValueToken));
        Assert.Equal("5", GetText(input, range.Last.ValueToken));

        Assert.Equal(6, range.Start);
        Assert.Equal(12, range.End);
        Assert.Equal(6, range.Length);
    }

    [Fact]
    public void Parse_MixedArguments()
    {
        const string input = "Drive [0..5] -Open -Print";

        CommandNode command = ParseValid(input);

        Assert.Collection(
            command.Arguments,
            argument => Assert.IsType<RangeNode>(argument),
            argument => Assert.IsType<FlagNode>(argument),
            argument => Assert.IsType<FlagNode>(argument));
    }

    #endregion

    #region Diagnostics

    [Fact]
    public void Parse_UnclosedRange_ExpectsClosingBracket()
    {
        ParseResult result = Parse("Drive [0..5");

        Assert.Equal(ParseStatus.Incomplete, result.Status);

        ParseDiagnostic diagnostic =
            Assert.IsType<ParseDiagnostic>(result.Diagnostic);

        Assert.Contains(
            TokenKind.ClosedBracket,
            diagnostic.ExpectedTokens);

        Assert.Equal(
            TokenKind.EndOfFile,
            diagnostic.ActualToken.TokenKind);
    }

    [Fact]
    public void Parse_IncompleteRange_ExpectsValue()
    {
        ParseResult result = Parse("Drive [0..");

        ParseDiagnostic diagnostic =
            Assert.IsType<ParseDiagnostic>(result.Diagnostic);

        Assert.Equal<TokenKind>(
            [
                TokenKind.Identifier,
                TokenKind.Integer,
                TokenKind.String
            ],
            diagnostic.ExpectedTokens);
    }

    [Fact]
    public void Parse_ExtraDot_ReportsCorrectPosition()
    {
        ParseResult result = Parse("Drive [0...5]");

        Assert.Equal(ParseStatus.Invalid, result.Status);

        ParseDiagnostic diagnostic =
            Assert.IsType<ParseDiagnostic>(result.Diagnostic);

        Assert.Equal(TokenKind.Dot, diagnostic.ActualToken.TokenKind);
        Assert.Equal(10, diagnostic.ActualToken.Start);
        Assert.Equal(1, diagnostic.ActualToken.Length);
    }

    [Fact]
    public void Parse_MissingWhitespace()
    {
        ParseResult result = Parse("Drive[0]");

        Assert.Equal(ParseStatus.Invalid, result.Status);

        ParseDiagnostic diagnostic =
            Assert.IsType<ParseDiagnostic>(result.Diagnostic);

        Assert.Contains(
            TokenKind.Whitespace,
            diagnostic.ExpectedTokens);
    }

    #endregion

    #region Partial AST

    [Fact]
    public void Parse_IncompleteCommand_PreservesArguments()
    {
        const string input = "Drive -GetDrives -";

        ParseResult result = Parse(input);

        Assert.Equal(ParseStatus.Incomplete, result.Status);

        CommandNode command =
            Assert.IsType<CommandNode>(result.Command);

        FlagNode flag = Assert.IsType<FlagNode>(
            Assert.Single(command.Arguments));

        Assert.Equal(
            "-GetDrives",
            GetText(input, flag.FlagToken));
    }

    [Fact]
    public void Parse_InvalidCommand_PreservesArguments()
    {
        ParseResult result = Parse("Drive [0] -Open @");

        Assert.Equal(ParseStatus.Invalid, result.Status);

        CommandNode command =
            Assert.IsType<CommandNode>(result.Command);

        Assert.Collection(
            command.Arguments,
            argument => Assert.IsType<ListNode>(argument),
            argument => Assert.IsType<FlagNode>(argument));
    }

    [Fact]
    public void Parse_PartialList_PreservesValues()
    {
        const string input = "Drive [0, 1,";

        ParseResult result = Parse(input);

        Assert.Equal(ParseStatus.Incomplete, result.Status);

        CommandNode command =
            Assert.IsType<CommandNode>(result.Command);

        PartialCollectionNode collection =
            Assert.IsType<PartialCollectionNode>(
                Assert.Single(command.Arguments));

        Assert.Equal(2, collection.Values.Count);

        Assert.Equal(
            "0",
            GetText(input, collection.Values[0].ValueToken));

        Assert.Equal(
            "1",
            GetText(input, collection.Values[1].ValueToken));
    }

    #endregion

    #region Helpers

    private static ParseResult Parse(string input)
    {
        Lexer lexer = new(input);

        Parser parser = new(lexer.Tokenize());

        return parser.Parse();
    }

    private static CommandNode ParseValid(string input)
    {
        ParseResult result = Parse(input);

        Assert.Equal(ParseStatus.Valid, result.Status);
        Assert.Null(result.Diagnostic);

        return Assert.IsType<CommandNode>(result.Command);
    }

    private static string GetText(string input, Token token)
    {
        return input.Substring(token.Start, token.Length);
    }

    #endregion
}