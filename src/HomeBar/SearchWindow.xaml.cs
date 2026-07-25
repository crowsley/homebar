using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using HomeBar.Models;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace HomeBar;

public partial class SearchWindow : Window
{
    private readonly List<SearchResult> _all;

    public SearchWindow(AppSettings settings)
    {
        InitializeComponent();
        _all = settings.Bars.SelectMany(bar => bar.Items
                .Where(item => !item.IsSeparator)
                .Select(item => new SearchResult(item.Name, $"{bar.Name} — {item.Path}", item)))
            .ToList();
        ResultsBox.ItemsSource = _all;
        Loaded += (_, _) => QueryBox.Focus();
    }

    private void QueryBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        var query = QueryBox.Text.Trim();
        ResultsBox.ItemsSource = string.IsNullOrWhiteSpace(query)
            ? _all
            : _all.Where(x => x.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                              x.Detail.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();
        ResultsBox.SelectedIndex = ResultsBox.Items.Count > 0 ? 0 : -1;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Close();
        else if (e.Key == Key.Enter) LaunchSelected();
        else if (e.Key == Key.Down && ResultsBox.Items.Count > 0)
        {
            ResultsBox.Focus();
            ResultsBox.SelectedIndex = Math.Min(ResultsBox.SelectedIndex + 1, ResultsBox.Items.Count - 1);
        }
    }

    private void ResultsBox_MouseDoubleClick(object sender, MouseButtonEventArgs e) => LaunchSelected();

    private void LaunchSelected()
    {
        if (ResultsBox.SelectedItem is not SearchResult result) return;
        Process.Start(new ProcessStartInfo(result.Item.Path) { UseShellExecute = true });
        Close();
    }

    private sealed record SearchResult(string Name, string Detail, PinnedItem Item);
}
