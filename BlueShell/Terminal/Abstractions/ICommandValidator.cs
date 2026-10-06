using BlueShell.Terminal.Commands.Validators;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Abstractions
{
    public interface ICommandValidator
    {
        Task<List<ValidatorResult>> Validate(List<string> arguments);
    }
}
