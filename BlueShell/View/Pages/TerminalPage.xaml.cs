using BlueShell.Terminal.Implementations;
using BlueShell.ViewModel;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

namespace BlueShell.View.Pages
{
    public sealed partial class TerminalPage : Page
    {
        private TabViewModel? _tabViewModel;
        private readonly TerminalDisplay _terminalDisplay;

        public TerminalPage()
        {
            InitializeComponent();

            _terminalDisplay = new TerminalDisplay(DataDisplay);
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            if (e.Parameter is TabViewModel tabViewModel)
            {
                _tabViewModel = tabViewModel;
            }

            TerminalControl.SetTabModel(_tabViewModel?.Tab);
            TerminalControl.SetTerminalDisplay(_terminalDisplay);
        }

        private void DataScrollViewer_ViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
        {
            if (sender is not ScrollViewer contentScroller)
            {
                return;
            }

            if (VisualTreeHelper.GetParent(contentScroller) is not Grid grid)
            {
                return;
            }

            if (grid.FindName("HeaderScrollViewer") is not ScrollViewer headerScroller)
            {
                return;
            }

            headerScroller.ChangeView(
                horizontalOffset: contentScroller.HorizontalOffset,
                verticalOffset: null,
                zoomFactor: null,
                disableAnimation: true);
        }
    }
}
