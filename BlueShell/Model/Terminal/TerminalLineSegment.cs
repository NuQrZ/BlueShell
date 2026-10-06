using Windows.UI;
using Windows.UI.Text;

namespace BlueShell.Model.Terminal
{
    public sealed class TerminalLineSegment(string text, bool isDark, Color? color, FontWeight fontWeight, FontStyle fontStyle)
    {
        public string Text { get; set; } = text;
        public bool IsDark { get; set; } = isDark;
        public Color? Color { get; set; } = color;
        public FontWeight FontWeight { get; set; } = fontWeight;
        public FontStyle FontStyle { get; set; } = fontStyle;
    }
}
