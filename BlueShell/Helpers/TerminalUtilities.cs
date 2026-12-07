using BlueShell.Terminal.Abstractions;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Windows.UI;

namespace BlueShell.Helpers
{
    public static class TerminalUtilities
    {
        private static Dictionary<string, Color> DarkThemeKeywordColors { get; } = new()
        {
            { "Exit", Color.FromArgb(255, 255, 80, 80) },
            { "Clear", Color.FromArgb(255, 0, 255, 200) },
            { "--Version", Color.FromArgb(255, 255, 185, 0) },
            { "Drive", Color.FromArgb(255, 70, 150, 255) },
            { "Simulate", Colors.MediumPurple }
        };

        private static Dictionary<string, Color> LightThemeKeywordColors { get; } = new()
        {
            { "Exit", Color.FromArgb(255, 210, 30, 30) },
            { "Clear", Color.FromArgb(255, 0, 170, 140) },
            { "--Version", Color.FromArgb(255, 190, 125, 0) },
            { "Drive", Color.FromArgb(255, 0, 90, 220) },
            { "Simulate", Colors.DarkViolet }
        };

        private static Color GetCommandColor(string command, ElementTheme elementTheme, Color defaultColor)
        {
            Dictionary<string, Color> colors =
                elementTheme == ElementTheme.Light
                    ? LightThemeKeywordColors
                    : DarkThemeKeywordColors;

            return colors.GetValueOrDefault(command, defaultColor);
        }

        private static readonly Regex TokenRegex = new("""\s+|\[[^\]]*(?:\]|$)|"[^"]*(?:"|$)|\S+""");

        public static MatchCollection GetTokens(string input) => TokenRegex.Matches(input);

        public static Color GetTextColor(
            string text,
            ITerminalCommand? command,
            int argumentIndex,
            ElementTheme theme,
            Color defaultColor)
        {
            if (argumentIndex == -1)
                return GetCommandColor(text, theme, defaultColor);

            return command?.GetArgumentColor(text, argumentIndex, theme == ElementTheme.Dark)
                   ?? defaultColor;
        }
    }
}
