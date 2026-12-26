using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace StageSidebar;

public class SearchWindow : Window
{
    public SearchWindow(List<IntPtr> windows, Action<IntPtr> open)
    {
        Width = 520; SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Topmost = true; ShowInTaskbar = false;
        var box = new TextBox { FontSize = 18, Padding = new Thickness(8), BorderThickness = new Thickness(0, 0, 0, 1) };
        var list = new ListBox { MaxHeight = 320, BorderThickness = new Thickness(0), FontSize = 13 };
        var panel = new StackPanel();
        panel.Children.Add(box);
        panel.Children.Add(list);
        Content = new Border { Child = panel, Padding = new Thickness(10), BorderThickness = new Thickness(1), BorderBrush = Brushes.Gray };

        void Filter()
        {
            list.ItemsSource = windows.Select(h => new KeyValuePair<IntPtr, string>(h, Native.GetTitle(h)))
                .Where(p => p.Value.Contains(box.Text, StringComparison.CurrentCultureIgnoreCase)).ToList();
            list.DisplayMemberPath = "Value";
            if (list.Items.Count > 0) list.SelectedIndex = 0;
        }
        bool closing = false;
        void Pick()
        {
            if (list.SelectedItem is KeyValuePair<IntPtr, string> p)
            {
                open(p.Key);
                if (!closing) Close();
            }
        }
        box.TextChanged += (_, _) => Filter();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
            else if (e.Key == Key.Enter) Pick();
            else if (e.Key is Key.Down or Key.Up && list.Items.Count > 0)
            {
                list.SelectedIndex = Math.Clamp(list.SelectedIndex + (e.Key == Key.Down ? 1 : -1), 0, list.Items.Count - 1);
                list.ScrollIntoView(list.SelectedItem);
                e.Handled = true;
            }
        };
        list.MouseLeftButtonUp += (_, _) => Pick();
        Closing += (_, _) => closing = true;
        Deactivated += (_, _) => { if (!closing) Close(); };
        Loaded += (_, _) => { Activate(); box.Focus(); Filter(); };
    }
}
