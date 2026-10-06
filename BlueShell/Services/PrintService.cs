using BlueShell.Terminal.Abstractions;

namespace BlueShell.Services
{
    public sealed class PrintService : IPrintService
    {
        public void PrintMessage(TerminalCommandContext context, string message, TerminalMessageKind terminalMessageKind)
        {
            context.TerminalOutput.WriteLine();
            context.TerminalOutput.WriteLine(message, terminalMessageKind);
            context.TerminalOutput.WriteLine();
        }
    }
}
