using BlueShell.Model.Terminal;
using BlueShell.Terminal.Abstractions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System.Collections.ObjectModel;

namespace BlueShell.Terminal.Implementations
{
    public sealed class TerminalDisplay(ListView listView) : ITerminalDisplay
    {
        private readonly ObservableCollection<DataDisplayItem> _flatItems = [];
        private readonly ObservableCollection<DataDisplayGroup> _groupCollection = [];
        private readonly CollectionViewSource _groupedSource = new()
        {
            IsSourceGrouped = true,
            ItemsPath = new PropertyPath("Items")
        };

        private bool _isGrouped;

        public void SetHeader(DataDisplayHeader header)
        {
            listView.Header = header;
        }
        public void BeginGroup()
        {
            Clear();
            _isGrouped = true;
            _groupedSource.Source = _groupCollection;
            listView.ItemsSource = _groupedSource.View;
        }

        public void AddItem(DataDisplayItem item)
        {
            if (_isGrouped)
            {
                return;
            }

            _flatItems.Add(item);
        }

        public void AddGroup(DataDisplayGroup group)
        {
            _groupCollection.Add(group);
        }

        public void Clear()
        {
            _isGrouped = false;

            _flatItems.Clear();
            _groupCollection.Clear();
            _groupedSource.Source = null;

            listView.Header = null;
            listView.ItemsSource = _flatItems;
        }
    }
}
