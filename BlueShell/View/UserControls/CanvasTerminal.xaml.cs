using BlueShell.Helpers;
using BlueShell.Model;
using BlueShell.Model.Terminal;
using BlueShell.Services;
using BlueShell.Terminal;
using BlueShell.Terminal.Abstractions;
using BlueShell.Terminal.Implementations;
using BlueShell.Terminal.Infrastructure;
using BlueShell.ViewModel;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using Windows.UI.Text;

namespace BlueShell.View.UserControls
{
    public sealed partial class CanvasTerminal : UserControl
    {
        private const double PageScrollFactor = 2;

        private bool _refreshPending;
        private bool _scrollToBottomPending;
        private bool _followingOutput = true;
        private bool _followCaretPending;
        private bool _updatingScrollView;
        private bool _isPointerSelecting;

        private readonly DispatcherTimer _dispatcherTimer = new()
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };

        private TabModel? _tabModel;

        private readonly TerminalViewModel _terminalViewModel;
        private readonly TerminalRenderer _terminalRenderer;
        private readonly TerminalBuffer _terminalBuffer;

        public CanvasTerminal()
        {
            InitializeComponent();

            _terminalBuffer = new TerminalBuffer(() => ActualTheme);
            ITerminalOutput terminalOutput = new TerminalOutput(_terminalBuffer, () => ActualTheme);

            TerminalCommandDispatcher dispatcher = new(TerminalCommandRegistry.Commands);

            _terminalViewModel = new TerminalViewModel(
                dispatcher,
                () => new TerminalCommandContext(terminalOutput, _tabModel, CancellationToken.None),
                new ClipboardService());

            _terminalRenderer = new TerminalRenderer(_terminalBuffer, _terminalViewModel, () => ActualTheme);

            _dispatcherTimer.Tick += DispatcherTimer_Tick;
            _terminalBuffer.Changed += TerminalBuffer_Changed;
            _terminalViewModel.CurrentLineChanged += TerminalViewModel_CurrentLineChanged;
            _terminalViewModel.CaretPositionChanged += TerminalViewModel_CaretPositionChanged;
        }

        public void SetTabModel(TabModel? tabModel)
        {
            _tabModel = tabModel;
        }

        private double GetCaretHorizontalOffset()
        {
            const double margin = 16;

            Point caretPoint = _terminalRenderer.GetCaretPoint(Terminal);

            double horizontalOffset = TerminalScrollView.HorizontalOffset;

            double viewportWidth = TerminalScrollView.ViewportWidth;

            double visibleRight = horizontalOffset + viewportWidth;

            if (caretPoint.X + margin > visibleRight)
            {
                horizontalOffset = caretPoint.X + margin - viewportWidth;
            }
            else if (caretPoint.X - margin < horizontalOffset)
            {
                horizontalOffset = caretPoint.X - margin;
            }

            return Math.Clamp(
                horizontalOffset,
                0,
                TerminalScrollView.ScrollableWidth);
        }

        private void UpdateScrollView(bool isCommandRunning)
        {
            float lineHeight = _terminalRenderer.LineHeight;

            int visibleLineCount = _terminalBuffer.Count + (isCommandRunning ? 0 : 1);
            double contentHeight = TerminalRenderer.PaddingTop + visibleLineCount * lineHeight + TerminalRenderer.PaddingTop;

            double contentWidth = _terminalRenderer.GetContentWidth();

            Terminal.Height = Math.Max(TerminalScrollView.ViewportHeight, contentHeight);

            Terminal.Width = Math.Max(TerminalScrollView.ViewportWidth, contentWidth);
        }

        private void RefreshTerminal(bool scrollToBottom, bool followCaret = false)
        {
            bool shouldScrollToBottom = followCaret || (scrollToBottom && _followingOutput);

            _updatingScrollView = true;

            try
            {
                UpdateScrollView(_terminalViewModel.IsCommandRunning);

                Terminal.Invalidate();
                TerminalScrollView.UpdateLayout();

                double? verticalOffset = shouldScrollToBottom
                    ? TerminalScrollView.ScrollableHeight
                    : null;

                double? horizontalOffset =
                    followCaret && !_terminalViewModel.IsCommandRunning
                        ? GetCaretHorizontalOffset()
                        : null;

                if (verticalOffset.HasValue || horizontalOffset.HasValue)
                {
                    TerminalScrollView.ChangeView(
                        horizontalOffset,
                        verticalOffset,
                        null,
                        true);
                }

                if (shouldScrollToBottom)
                {
                    _followingOutput = true;
                }
            }
            finally
            {
                _updatingScrollView = false;
            }
        }

        private void RequestRefresh(
            bool scrollToBottom,
            bool followCaret = false)
        {
            _scrollToBottomPending |= scrollToBottom;
            _followCaretPending |= followCaret;

            if (_refreshPending)
            {
                return;
            }

            _refreshPending = true;

            DispatcherQueue.TryEnqueue(() =>
            {
                _refreshPending = false;

                bool shouldScrollToBottom = _scrollToBottomPending;
                bool shouldFollowCaret = _followCaretPending;

                _scrollToBottomPending = false;
                _followCaretPending = false;

                RefreshTerminal(
                    shouldScrollToBottom,
                    shouldFollowCaret);
            });
        }

        private void AddInputSegments(TerminalLine terminalLine, string input)
        {
            int index = 0;

            while (index < input.Length)
            {
                int start = index;
                bool isWhitespace = char.IsWhiteSpace(input[index]);

                while (index < input.Length &&
                       char.IsWhiteSpace(input[index]) == isWhitespace)
                {
                    index++;
                }

                string text = input[start..index];

                Color color = isWhitespace
                    ? _terminalRenderer.DefaultTextColor
                    : TerminalUtilities.GetCommandColor(
                        text,
                        _terminalRenderer.ResolvedTheme,
                        _terminalRenderer.DefaultTextColor);

                terminalLine.AddSegment(
                    new TerminalLineSegment(
                        text,
                        ActualTheme == ElementTheme.Dark,
                        color,
                        FontWeights.Normal,
                        FontStyle.Normal));
            }
        }

        private async Task SubmitLineAsync()
        {
            string currentLine = _terminalViewModel.TakeCurrentLine();

            TerminalLine terminalLine = new();

            terminalLine.AddSegment(
                new TerminalLineSegment(
                    TerminalRenderer.Prompt,
                    ActualTheme == ElementTheme.Dark,
                    _terminalRenderer.DefaultTextColor,
                    FontWeights.Normal,
                    FontStyle.Normal));

            AddInputSegments(terminalLine, currentLine);

            _terminalBuffer.AddTerminalLine(terminalLine);

            _terminalRenderer.CaretVisible = false;

            try
            {
                await _terminalViewModel.SubmitAsync(currentLine);
            }
            finally
            {
                _terminalRenderer.CaretVisible = true;
                RefreshTerminal(true);
            }
        }

        private IEnumerable<ITerminalCommand> CommandSuggestions
        {
            get
            {
                string currentToken = _terminalViewModel.GetCurrentToken();

                List<ITerminalCommand> commands =
                [
                    .. TerminalCommandRegistry.Commands.Where(command =>
                    command.CommandName.StartsWith(
                        currentToken,
                        StringComparison.OrdinalIgnoreCase))
                ];

                return commands.Any(command => command.CommandName == currentToken) ? [] : commands;
            }
        }

        private void ShowCompletionPopup(IEnumerable<ITerminalCommand> commands)
        {
            CompletionPopup.IsOpen = false;
            CompletionList.Items.Clear();

            foreach (ITerminalCommand command in commands)
            {
                CompletionList.Items.Add(command.CommandName);
            }

            if (CompletionList.Items.Count == 0)
            {
                CompletionPopup.IsOpen = false;
                return;
            }

            CompletionList.SelectedIndex = 0;

            Point caretPoint = _terminalRenderer.GetCaretPoint(Terminal);

            GeneralTransform transform = Terminal.TransformToVisual(RootGrid);
            Point popupPoint = transform.TransformPoint(caretPoint);

            CompletionPopup.HorizontalOffset = popupPoint.X;

            CompletionPopup.IsOpen = true;

            CompletionList.UpdateLayout();

            double popupHeight = CompletionList.ActualHeight;

            double spaceBelow =
                RootGrid.ActualHeight -
                (popupPoint.Y + _terminalRenderer.LineHeight);

            bool showAbove = spaceBelow < popupHeight;

            CompletionPopup.VerticalOffset = showAbove
                ? popupPoint.Y - popupHeight - 12
                : popupPoint.Y + _terminalRenderer.LineHeight;
        }

        private async Task<bool> HandleKeyActionAsync(TerminalKeyAction terminalKeyAction)
        {
            switch (terminalKeyAction)
            {
                case TerminalKeyAction.None:
                    return false;

                case TerminalKeyAction.BlockInput:
                    return true;

                case TerminalKeyAction.ZoomIn:
                    _terminalRenderer.ZoomIn();
                    RefreshTerminal(true);
                    return true;

                case TerminalKeyAction.ZoomOut:
                    _terminalRenderer.ZoomOut();
                    RefreshTerminal(true);
                    return true;

                case TerminalKeyAction.Cancel:
                    _terminalViewModel.Cancel();
                    return true;

                case TerminalKeyAction.MoveCaretLeft:
                    _terminalViewModel.MoveCaretLeft();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.MoveCaretRight:
                    _terminalViewModel.MoveCaretRight();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.MoveCaretWordLeft:
                    _terminalViewModel.MoveCaretWordLeft();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.MoveCaretWordRight:
                    _terminalViewModel.MoveCaretWordRight();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.Delete:
                    _terminalViewModel.Delete();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.ControlDelete:
                    _terminalViewModel.ControlDelete();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.SelectCaretLeft:
                    _terminalViewModel.SelectCaretLeft();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.SelectCaretRight:
                    _terminalViewModel.SelectCaretRight();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.SelectWordLeft:
                    _terminalViewModel.SelectWordLeft();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.SelectWordRight:
                    _terminalViewModel.SelectWordRight();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.SelectHome:
                    _terminalViewModel.SelectHome();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.SelectEnd:
                    _terminalViewModel.SelectEnd();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.SelectAll:
                    _terminalViewModel.SelectAll();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.ClearSelection:
                    _terminalViewModel.ClearSelection();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.Copy:
                    _terminalViewModel.Copy();
                    return true;

                case TerminalKeyAction.Paste:
                    await _terminalViewModel.PasteAsync();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.Cut:
                    _terminalViewModel.Cut();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.GoToHome:
                    _terminalViewModel.GoToHome();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.GoToEnd:
                    _terminalViewModel.GoToEnd();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.PageUp:
                    ScrollPageUp();
                    return true;

                case TerminalKeyAction.PageDown:
                    ScrollPageDown();
                    return true;

                case TerminalKeyAction.HistoryPrevious:
                    _terminalViewModel.HistoryPrevious();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.HistoryNext:
                    _terminalViewModel.HistoryNext();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.Backspace:
                    _terminalViewModel.Backspace();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.ControlBackspace:
                    _terminalViewModel.ControlBackspace();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.Undo:
                    _terminalViewModel.Undo();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.Redo:
                    _terminalViewModel.Redo();
                    Terminal.Invalidate();
                    return true;

                case TerminalKeyAction.Submit:
                    await SubmitLineAsync();
                    return true;

                case TerminalKeyAction.ShowCompletionsBox:
                    ShowCompletionPopup(CommandSuggestions);
                    return true;

                default:
                    return false;
            }
        }

        private void ScrollPageUp()
        {
            double scrollAmount = TerminalScrollView.ViewportHeight * PageScrollFactor;

            double targetOffset = Math.Max(
                0,
                TerminalScrollView.VerticalOffset - scrollAmount);

            TerminalScrollView.ChangeView(null, targetOffset, null, true);
        }

        private void ScrollPageDown()
        {
            double scrollAmount = TerminalScrollView.ViewportHeight * PageScrollFactor;

            double targetOffset = Math.Min(
                TerminalScrollView.ScrollableHeight,
                TerminalScrollView.VerticalOffset + scrollAmount);

            TerminalScrollView.ChangeView(null, targetOffset, null, true);
        }

        private void MoveCompletionSelection(int direction)
        {
            if (CompletionList.Items.Count == 0)
            {
                return;
            }

            int index = CompletionList.SelectedIndex + direction;

            if (index < 0)
            {
                index = CompletionList.Items.Count - 1;
            }
            else if (index >= CompletionList.Items.Count)
            {
                index = 0;
            }

            CompletionList.SelectedIndex = index;
            CompletionList.ScrollIntoView(CompletionList.SelectedItem);
        }

        private void AcceptCompletion()
        {
            if (CompletionList.SelectedItem is not string command)
            {
                return;
            }

            _terminalViewModel.ReplaceCurrentToken(command);

            CompletionPopup.IsOpen = false;
            Terminal.Invalidate();
        }

        private void DispatcherTimer_Tick(object? sender, object e)
        {
            if (_terminalViewModel.IsCommandRunning)
            {
                return;
            }

            _terminalRenderer.CaretVisible = !_terminalRenderer.CaretVisible;

            Terminal.Invalidate();
        }

        private void TerminalViewModel_CurrentLineChanged(object? sender, EventArgs e)
        {
            RequestRefresh(true, true);

            if (_terminalViewModel.CurrentLine == "")
            {
                CompletionPopup.IsOpen = false;
                return;
            }

            ShowCompletionPopup(CommandSuggestions);
        }

        private void TerminalViewModel_CaretPositionChanged(object? sender, EventArgs e)
        {
            if (!_isPointerSelecting)
            {
                RequestRefresh(true, followCaret: true);
            }

            if (_terminalViewModel.CurrentLine == "")
            {
                CompletionPopup.IsOpen = false;
                return;
            }

            ShowCompletionPopup(CommandSuggestions);
        }

        private void TerminalUserControl_ActualThemeChanged(FrameworkElement sender, object args)
        {
            Terminal.Invalidate();
        }

        private void TerminalBuffer_Changed(object? sender, EventArgs e)
        {
            RequestRefresh(true);
        }

        private void TerminalScrollView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RefreshTerminal(true);
        }

        private void Terminal_RegionsInvalidated(CanvasVirtualControl sender, CanvasRegionsInvalidatedEventArgs eventArgs)
        {
            _terminalRenderer.Draw(sender, eventArgs);
        }

        private void TerminalUserControl_CharacterReceived(UIElement sender, CharacterReceivedRoutedEventArgs eventArgs)
        {
            if (_terminalViewModel.IsCommandRunning || TerminalKeyHandler.IsKeyDown(VirtualKey.Control))
            {
                return;
            }

            int intChar = eventArgs.Character;

            if (intChar < 32 || intChar == 127)
            {
                return;
            }

            string text = char.ConvertFromUtf32(intChar);

            _terminalViewModel.InsertText(text);

            Terminal.Invalidate();

            eventArgs.Handled = true;
        }

        private void TerminalUserControl_Loaded(object sender, RoutedEventArgs eventArgs)
        {
            Focus(FocusState.Programmatic);

            _terminalRenderer.CaretVisible = true;

            _dispatcherTimer.Start();

            RefreshTerminal(true);
        }

        private void TerminalUserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            _dispatcherTimer.Stop();
        }

        private void TerminalUserControl_PointerPressed(object sender, PointerRoutedEventArgs eventArgs)
        {
            Focus(FocusState.Pointer);

            _terminalRenderer.CaretVisible = true;

            _dispatcherTimer.Start();

            Terminal.Invalidate();

            eventArgs.Handled = true;
        }

        private void TerminalUserControl_LostFocus(object sender, RoutedEventArgs e)
        {
            _dispatcherTimer.Stop();

            _terminalRenderer.CaretVisible = false;

            Terminal.Invalidate();
        }

        private async void TerminalUserControl_KeyDown(object sender, KeyRoutedEventArgs eventArgs)
        {
            if (CompletionPopup.IsOpen)
            {
                switch (eventArgs.Key)
                {
                    case VirtualKey.Up:
                        MoveCompletionSelection(-1);
                        eventArgs.Handled = true;
                        return;

                    case VirtualKey.Down:
                        MoveCompletionSelection(1);
                        eventArgs.Handled = true;
                        return;

                    case VirtualKey.Tab:
                        AcceptCompletion();
                        eventArgs.Handled = true;
                        return;

                    case VirtualKey.Escape:
                        CompletionPopup.IsOpen = false;
                        eventArgs.Handled = true;
                        return;
                }
            }

            TerminalKeyAction terminalKeyAction =
                TerminalKeyHandler.HandleKey(
                    eventArgs.OriginalKey,
                    eventArgs.Key,
                    _terminalViewModel.IsCommandRunning);

            eventArgs.Handled = await HandleKeyActionAsync(terminalKeyAction);
        }

        private void TerminalUserControl_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
        {
            if (!TerminalKeyHandler.IsKeyDown(VirtualKey.Control))
            {
                return;
            }

            PointerPoint pointerPoint = e.GetCurrentPoint(Terminal);
            PointerPointProperties pointerPointProperties = pointerPoint.Properties;

            int mouseWheelDelta = pointerPointProperties.MouseWheelDelta;

            if (mouseWheelDelta > 0)
            {
                _terminalRenderer.ZoomIn();
            }
            else if (mouseWheelDelta < 0)
            {
                _terminalRenderer.ZoomOut();
            }

            RefreshTerminal(true);

            e.Handled = true;
        }

        private void TerminalScrollView_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (_updatingScrollView)
            {
                return;
            }

            const double tolerance = 2;

            double distanceFromBottom = TerminalScrollView.ScrollableHeight - TerminalScrollView.VerticalOffset;

            _followingOutput = distanceFromBottom <= tolerance;
        }

        private void Terminal_PointerPressed(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_terminalViewModel.IsCommandRunning)
            {
                return;
            }

            PointerPoint pointerPoint = eventArgs.GetCurrentPoint(Terminal);

            bool isInCurrentLine = _terminalRenderer.IsPointOnCurrentInput((float)pointerPoint.Position.Y);
            bool isLeftButtonPressed = pointerPoint.Properties.IsLeftButtonPressed;

            if (!isLeftButtonPressed || !isInCurrentLine)
            {
                _isPointerSelecting = false;
                return;
            }

            _isPointerSelecting = true;

            double mouseX = pointerPoint.Position.X;
            int caretPosition = _terminalRenderer.GetCaretPositionFromX(Terminal, (float)mouseX);

            Terminal.CapturePointer(eventArgs.Pointer);

            _terminalViewModel.StartPointerSelection(caretPosition);
            Terminal.Invalidate();
        }

        private void Terminal_PointerMoved(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (!_isPointerSelecting)
            {
                return;
            }

            double mouseX = eventArgs.GetCurrentPoint(Terminal).Position.X;
            int caretPosition = _terminalRenderer.GetCaretPositionFromX(Terminal, (float)mouseX);

            _terminalViewModel.UpdatePointerSelection(caretPosition);
            Terminal.Invalidate();
        }

        private void Terminal_PointerReleased(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (!_isPointerSelecting)
            {
                return;
            }

            _terminalViewModel.ReleasePointerSelection();
            Terminal.ReleasePointerCapture(eventArgs.Pointer);
            _isPointerSelecting = false;
            Terminal.Invalidate();
        }

        private void Terminal_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            _terminalViewModel.SelectAll();
            Terminal.Invalidate();
        }

        private void Terminal_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
        {
            _isPointerSelecting = false;
        }

        private void Terminal_PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.IBeam);
        }

        private void Terminal_PointerExited(object sender, PointerRoutedEventArgs e)
        {
            ProtectedCursor = null;
        }

        private void CompletionList_ItemClick(object sender, ItemClickEventArgs e)
        {
            if (e.ClickedItem is not string command)
            {
                return;
            }

            _terminalViewModel.ReplaceCurrentToken(command);

            CompletionPopup.IsOpen = false;
            Terminal.Invalidate();
        }
    }
}