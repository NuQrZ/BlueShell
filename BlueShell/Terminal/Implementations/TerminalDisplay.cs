using BlueShell.Model.Terminal;
using BlueShell.Terminal.Abstractions;
using Microsoft.UI.Xaml.Controls;

namespace BlueShell.Terminal.Implementations
{
    public sealed class TerminalDisplay(ListView listView) : ITerminalDisplay
    {
        public void AddItem(DataDisplayItem item)
        {
            listView.Items.Add(item);
        }

        public void SetHeader(DataDisplayHeader header)
        {
            listView.Header = header;
        }

        public void Clear()
        {
            listView.Items.Clear();
        }
    }
}
