using BlueShell.Terminal.Abstractions;

namespace BlueShell.Terminal.Commands.Validators
{
    public sealed class ValidatorResult
    {
        public required string Message { get; init; }
        public required TerminalMessageKind MessageKind { get; init; }
    }
}
