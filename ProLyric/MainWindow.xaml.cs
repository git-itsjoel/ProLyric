using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ProLyric;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private DateTime _sectionPopupClosedAtUtc = DateTime.MinValue;
    private DateTime _shortcutsPopupClosedAtUtc = DateTime.MinValue;
    private Point _slideDragStartPoint;
    private ViewModels.SlideViewModel? _draggedSlide;
    private ListBoxItem? _currentDropTargetItem;

    public static readonly DependencyProperty IsDropTargetProperty =
        DependencyProperty.RegisterAttached(
            "IsDropTarget",
            typeof(bool),
            typeof(MainWindow),
            new PropertyMetadata(false));

    public static bool GetIsDropTarget(DependencyObject obj) => (bool)obj.GetValue(IsDropTargetProperty);
    public static void SetIsDropTarget(DependencyObject obj, bool value) => obj.SetValue(IsDropTargetProperty, value);

    public MainWindow()
    {
        InitializeComponent();
        Services.WindowThemeHelper.Attach(this);
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        bool isMax = WindowState == WindowState.Maximized;
        RootLayoutGrid.Margin = isMax ? new Thickness(7) : new Thickness(0);
        BtnMaximizeRestore.ToolTip = isMax ? "Restore Down" : "Maximize";
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e)
    {
        SystemCommands.MinimizeWindow(this);
    }

    private void BtnMaximizeRestore_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
            SystemCommands.RestoreWindow(this);
        else
            SystemCommands.MaximizeWindow(this);
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        SystemCommands.CloseWindow(this);
    }

    private void LstSlides_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _slideDragStartPoint = e.GetPosition(LstSlides);
        var item = FindVisualAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
        _draggedSlide = item?.DataContext as ViewModels.SlideViewModel;
    }

    private void LstSlides_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggedSlide is null)
            return;

        Point currentPos = e.GetPosition(LstSlides);
        Vector diff = _slideDragStartPoint - currentPos;

        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var slideToDrag = _draggedSlide;
        _draggedSlide = null;

        var item = LstSlides.ItemContainerGenerator.ContainerFromItem(slideToDrag) as DependencyObject ?? LstSlides;
        DragDrop.DoDragDrop(item, slideToDrag, DragDropEffects.Move);
        ClearDropTargetHighlight();
    }

    private void LstSlides_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(ViewModels.SlideViewModel)))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;

        Point pos = e.GetPosition(LstSlides);
        ScrollListBoxDuringDrag(pos);

        var sourceSlide = e.Data.GetData(typeof(ViewModels.SlideViewModel)) as ViewModels.SlideViewModel;
        var targetItem = FindListBoxItemAtPoint(LstSlides, pos);
        var targetSlide = targetItem?.DataContext as ViewModels.SlideViewModel;

        if (targetItem is not null && targetSlide is not null && !ReferenceEquals(targetSlide, sourceSlide))
        {
            SetDropTargetHighlight(targetItem);
        }
        else
        {
            ClearDropTargetHighlight();
        }
    }

    private void LstSlides_DragLeave(object sender, DragEventArgs e)
    {
        ClearDropTargetHighlight();
    }

    private void LstSlides_Drop(object sender, DragEventArgs e)
    {
        ClearDropTargetHighlight();

        if (!e.Data.GetDataPresent(typeof(ViewModels.SlideViewModel)) ||
            DataContext is not ViewModels.MainViewModel vm)
        {
            return;
        }

        if (e.Data.GetData(typeof(ViewModels.SlideViewModel)) is not ViewModels.SlideViewModel sourceSlide)
            return;

        var targetItem = FindListBoxItemAtPoint(LstSlides, e.GetPosition(LstSlides));
        if (targetItem?.DataContext is ViewModels.SlideViewModel targetSlide)
        {
            vm.MoveSlide(sourceSlide, targetSlide);
        }
        else if (vm.Slides.Count > 0)
        {
            vm.MoveSlide(sourceSlide, vm.Slides[^1]);
        }

        e.Handled = true;
    }

    private void SetDropTargetHighlight(ListBoxItem item)
    {
        if (ReferenceEquals(_currentDropTargetItem, item))
            return;

        ClearDropTargetHighlight();
        _currentDropTargetItem = item;
        SetIsDropTarget(item, true);
    }

    private void ClearDropTargetHighlight()
    {
        if (_currentDropTargetItem is not null)
        {
            SetIsDropTarget(_currentDropTargetItem, false);
            _currentDropTargetItem = null;
        }
    }

    private void ScrollListBoxDuringDrag(Point pos)
    {
        var sv = FindVisualDescendant<ScrollViewer>(LstSlides);
        if (sv is null) return;

        const double edgeZone = 28.0;
        const double scrollStep = 14.0;

        if (pos.Y < edgeZone)
            sv.ScrollToVerticalOffset(Math.Max(0, sv.VerticalOffset - scrollStep));
        else if (pos.Y > LstSlides.ActualHeight - edgeZone)
            sv.ScrollToVerticalOffset(sv.VerticalOffset + scrollStep);
    }

    private static ListBoxItem? FindListBoxItemAtPoint(ListBox listBox, Point point)
    {
        var hit = VisualTreeHelper.HitTest(listBox, point);
        return FindVisualAncestor<ListBoxItem>(hit?.VisualHit);
    }

    private static T? FindVisualAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private static T? FindVisualDescendant<T>(DependencyObject? root) where T : DependencyObject
    {
        if (root is null) return null;
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                return match;
            var nested = FindVisualDescendant<T>(child);
            if (nested is not null)
                return nested;
        }
        return null;
    }

    private void BtnSectionSelection_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.MainViewModel vm || vm.SelectedSlide is null)
            return;

        if ((DateTime.UtcNow - _sectionPopupClosedAtUtc).TotalMilliseconds < 200)
            return;

        vm.IsSectionPickerOpen = !vm.IsSectionPickerOpen;
    }

    private void SectionPopup_Closed(object? sender, EventArgs e)
    {
        _sectionPopupClosedAtUtc = DateTime.UtcNow;
    }

    private void SectionPopup_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && DataContext is ViewModels.MainViewModel vm)
        {
            vm.IsSectionPickerOpen = false;
            e.Handled = true;
        }
    }

    private void BtnShortcuts_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.MainViewModel vm)
            return;

        if ((DateTime.UtcNow - _shortcutsPopupClosedAtUtc).TotalMilliseconds < 200)
            return;

        vm.IsShortcutsPopupOpen = !vm.IsShortcutsPopupOpen;
    }

    private void ShortcutsPopup_Closed(object? sender, EventArgs e)
    {
        _shortcutsPopupClosedAtUtc = DateTime.UtcNow;
    }

    private void ShortcutsPopup_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && DataContext is ViewModels.MainViewModel vm)
        {
            vm.IsShortcutsPopupOpen = false;
            e.Handled = true;
        }
    }

    private void TxtLang_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (sender is TextBox tb)
            {
                e.Handled = true;
                tb.Focus();
                Point pt = e.GetPosition(tb);
                int charIndex = tb.GetCharacterIndexFromPoint(pt, true);
                if (charIndex >= 0 && charIndex < tb.Text.Length)
                {
                    Rect rect = tb.GetRectFromCharacterIndex(charIndex);
                    if (pt.X > rect.Left + rect.Width / 2)
                    {
                        charIndex++;
                    }
                }
                else if (charIndex < 0 || pt.Y > tb.ActualHeight / 2)
                {
                    charIndex = tb.Text.Length;
                }

                bool isLang1 = (tb == TxtLang1);
                SplitActiveSlide(charIndex, isLang1);
            }
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        bool ctrl = (mods & ModifierKeys.Control) != 0;
        bool shift = (mods & ModifierKeys.Shift) != 0;
        bool alt = (mods & ModifierKeys.Alt) != 0;

        Key key = e.Key == Key.System ? e.SystemKey : (e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key);

        if (key == Key.Escape && DataContext is ViewModels.MainViewModel escapeVm)
        {
            if (escapeVm.IsSectionPickerOpen)
            {
                escapeVm.IsSectionPickerOpen = false;
                e.Handled = true;
                return;
            }
            if (escapeVm.IsShortcutsPopupOpen)
            {
                escapeVm.IsShortcutsPopupOpen = false;
                e.Handled = true;
                return;
            }
        }

        if (!ctrl && !shift && !alt && key == Key.F1 && DataContext is ViewModels.MainViewModel f1Vm)
        {
            f1Vm.IsShortcutsPopupOpen = !f1Vm.IsShortcutsPopupOpen;
            e.Handled = true;
            return;
        }

        if (ctrl && !shift && !alt && key == Key.Enter)
        {
            e.Handled = true;
            if (TxtLang1.IsFocused)
                SplitActiveSlide(TxtLang1.SelectionStart, isLang1: true);
            else if (TxtLang2.IsFocused)
                SplitActiveSlide(TxtLang2.SelectionStart, isLang1: false);
            else
                SplitActiveSlide(-1, isLang1: true);
            return;
        }

        if (ctrl && !shift && !alt && key == Key.Back)
        {
            if (TxtLang1.IsFocused && IsAtFirstLine(TxtLang1))
            {
                if (MergeActiveSlideIntoPrevious(isLang1: true))
                    e.Handled = true;
                return;
            }

            if (TxtLang2.IsFocused && IsAtFirstLine(TxtLang2))
            {
                if (MergeActiveSlideIntoPrevious(isLang1: false))
                    e.Handled = true;
                return;
            }

            if (Keyboard.FocusedElement is not TextBox)
            {
                if (MergeActiveSlideIntoPrevious(isLang1: true))
                    e.Handled = true;
                return;
            }
        }

        if (ctrl && !shift && !alt && key == Key.N)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.NewSongCommand.Execute(null);
            return;
        }

        if (ctrl && !shift && !alt && key == Key.S)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.SaveSongCommand.Execute(null);
            return;
        }

        if (ctrl && !shift && !alt && key == Key.E)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.ExportProCommand.Execute(null);
            return;
        }

        if (ctrl && !shift && !alt && key == Key.O)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.OpenLibraryCommand.Execute(null);
            return;
        }

        if (ctrl && !shift && !alt && key == Key.D)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.OpenSongDbCommand.Execute(null);
            return;
        }

        if (ctrl && !shift && !alt && key == Key.B)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.OpenBulkPasteCommand.Execute(null);
            return;
        }

        if (ctrl && shift && !alt && key == Key.T)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.TransliterateAllSlidesCommand.Execute(null);
            return;
        }

        if (ctrl && !shift && !alt && key == Key.T)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.TransliterateCurrentSlideCommand.Execute(null);
            return;
        }

        if (ctrl && !shift && !alt && (key == Key.M || key == Key.OemPlus || key == Key.Add))
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.AddSlideCommand.Execute(null);
            return;
        }

        if (alt && !ctrl && !shift && key == Key.Up)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.MoveUpCommand.Execute(null);
            return;
        }

        if (alt && !ctrl && !shift && key == Key.Down)
        {
            e.Handled = true;
            if (DataContext is ViewModels.MainViewModel vm)
                vm.MoveDownCommand.Execute(null);
            return;
        }
    }

    private static bool IsAtFirstLine(TextBox tb)
    {
        if (tb.SelectionLength != 0)
            return false;

        int caret = Math.Clamp(tb.SelectionStart, 0, tb.Text.Length);
        return tb.GetLineIndexFromCharacterIndex(caret) == 0;
    }

    private bool MergeActiveSlideIntoPrevious(bool isLang1)
    {
        if (DataContext is not ViewModels.MainViewModel vm)
            return false;

        int? joinCaret = vm.MergeSlideIntoPrevious(isLang1);
        if (joinCaret is null)
            return false;

        Dispatcher.BeginInvoke(() =>
        {
            var targetBox = isLang1 ? TxtLang1 : TxtLang2;
            targetBox.Focus();
            targetBox.CaretIndex = Math.Clamp(joinCaret.Value, 0, targetBox.Text.Length);
        });
        return true;
    }

    private void SplitActiveSlide(int caret, bool isLang1)
    {
        if (DataContext is not ViewModels.MainViewModel vm || vm.SelectedSlide is null)
            return;

        vm.SplitSlide(caret, isLang1);

        Dispatcher.BeginInvoke(() =>
        {
            if (isLang1)
            {
                TxtLang1.Focus();
                TxtLang1.CaretIndex = 0;
            }
            else
            {
                TxtLang2.Focus();
                TxtLang2.CaretIndex = 0;
            }
        });
    }
}
