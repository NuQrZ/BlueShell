using BlueShell.Language.Lexing;

string input = "";

while (true)
{
    Console.Clear();

    Console.WriteLine($"Input: {input}");
    Console.WriteLine();
    Console.WriteLine($"{"Kind",-20} {"Value",-20} {"Start",-8} Length");
    Console.WriteLine(new string('-', 60));

    Lexer lexer = new(input);

    foreach (Token token in lexer.Tokenize())
    {
        string value = input.Substring(token.Start, token.Length);

        Console.WriteLine(
            $"{token.TokenKind,-20} {value,-20} {token.Start,-8} {token.Length}");
    }

    ConsoleKeyInfo key = Console.ReadKey(intercept: true);

    if (key.Key == ConsoleKey.Escape)
        break;

    if (key.Key == ConsoleKey.Backspace)
    {
        if (input.Length > 0)
            input = input[..^1];
    }
    else if (!char.IsControl(key.KeyChar))
    {
        input += key.KeyChar;
    }
}