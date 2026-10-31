using BlueShell.Model.Terminal;

namespace BlueShell.Terminal.Abstractions
{
    public interface ITerminalDisplay
    {
        void SetHeader(DataDisplayHeader header);
        void BeginGroup();
        void AddItem(DataDisplayItem item);
        void AddGroup(DataDisplayGroup group);
        void Clear();
    }
}
