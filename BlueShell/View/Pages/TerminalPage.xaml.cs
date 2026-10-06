using BlueShell.Terminal.Abstractions;
using BlueShell.Terminal.Implementations;
using BlueShell.ViewModel;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace BlueShell.View.Pages
{
    public sealed partial class TerminalPage : Page
    {
        private TabViewModel? _tabViewModel;
        private readonly ITerminalDisplay _terminalDisplay;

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
    }
}
