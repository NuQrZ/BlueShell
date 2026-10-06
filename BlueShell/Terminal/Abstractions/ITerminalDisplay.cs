using BlueShell.Model.Terminal;

namespace BlueShell.Terminal.Abstractions
{
    public interface ITerminalDisplay
    {
        void SetHeader(DataDisplayHeader header);
        void AddItem(DataDisplayItem item);
        void Clear();
    }
}
