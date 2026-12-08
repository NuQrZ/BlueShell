using BlueShell.Terminal.Abstractions;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Commands
{
    public sealed class SimulateCommand : ITerminalCommand
    {
        public string CommandName => "Simulate";

        public int MinArguments => 0;
        public int MaxArguments => 1;

        public async Task ExecuteAsync(TerminalCommandContext context, List<string> arguments)
        {
            long totalLines;

            if (arguments.Count == 0)
            {
                totalLines = 10000;
            }
            else
            {
                string totalLinesArgument = arguments[0];

                if (!long.TryParse(totalLinesArgument, out totalLines))
                {
                    context.TerminalOutput.WriteLine();
                    context.TerminalOutput.WriteLine($">> The input does not contain a valid number: \"{totalLines}\"!", TerminalMessageKind.Error);
                    context.TerminalOutput.WriteLine();
                    return;
                }

                switch (totalLines)
                {
                    case < 0:
                        context.TerminalOutput.WriteLine();
                        context.TerminalOutput.WriteLine(">> Negative number???", TerminalMessageKind.Warning);
                        context.TerminalOutput.WriteLine();
                        return;
                    case > int.MaxValue:
                        context.TerminalOutput.WriteLine();
                        context.TerminalOutput.WriteLine(">> Int32 overflow.", TerminalMessageKind.Warning);
                        context.TerminalOutput.WriteLine();
                        return;
                }
            }

            const int linesPerFrame = 777;

            List<string> batch = [with(linesPerFrame)];

            context.TerminalOutput.WriteLine();

            for (int i = 0; i <= totalLines; i++)
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                batch.Add(i.ToString());

                if (batch.Count == linesPerFrame)
                {
                    context.TerminalOutput.WriteLines(batch, TerminalMessageKind.PrintOutput);

                    batch.Clear();

                    await Task.Delay(5, context.CancellationToken);
                }
            }

            if (batch.Count > 0)
            {
                context.TerminalOutput.WriteLines(batch, TerminalMessageKind.PrintOutput);
            }

            context.TerminalOutput.WriteLine();
            context.TerminalOutput.Write("Info: ", TerminalMessageKind.Info);
            context.TerminalOutput.Write("Simulation complete!", TerminalMessageKind.Success);
            context.TerminalOutput.WriteLine();
            context.TerminalOutput.WriteLine();
        }
    }
}
