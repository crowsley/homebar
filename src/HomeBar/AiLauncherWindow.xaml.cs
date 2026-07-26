using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using HomeBar.Models;
using Clipboard = System.Windows.Clipboard;
using MessageBox = System.Windows.MessageBox;

namespace HomeBar;

public partial class AiLauncherWindow : Window
{
    private readonly BarSettings _settings;

    public AiLauncherWindow(BarSettings settings, string? initialPrompt = null)
    {
        InitializeComponent();
        _settings = settings;
        SelectProvider(settings.AiProvider);
        PromptBox.Text = initialPrompt ?? "";
        Loaded += (_, _) => PromptBox.Focus();
    }

    private void Clipboard_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Clipboard.ContainsText()) PromptBox.Text = Clipboard.GetText();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"The clipboard could not be read.\n\n{ex.Message}", "Home Bar");
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e) => PromptBox.Clear();

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var prompt = $"{_settings.AiPromptPrefix}{PromptBox.Text}".Trim();
        if (string.IsNullOrWhiteSpace(prompt))
        {
            MessageBox.Show("Write a prompt first.", "Home Bar");
            return;
        }

        var provider = (ProviderBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "ChatGPT";
        var encoded = Uri.EscapeDataString(prompt);
        var template = provider switch
        {
            "ChatGPT" => "https://chatgpt.com/?q={query}",
            "Microsoft Copilot" => "https://copilot.microsoft.com/",
            "Google Gemini" => "https://gemini.google.com/app",
            "Claude" => "https://claude.ai/new",
            "Perplexity" => "https://www.perplexity.ai/search?q={query}",
            _ => _settings.CustomAiUrl
        };
        if (string.IsNullOrWhiteSpace(template))
        {
            MessageBox.Show("Configure the Custom AI URL in Home Bar settings first.", "Home Bar");
            return;
        }

        Clipboard.SetText(prompt);
        var supportsPromptLinks = template.Contains("{query}", StringComparison.OrdinalIgnoreCase);
        if (!supportsPromptLinks)
        {
            MessageBox.Show(
                $"Your prompt has been copied.\n\n{provider} does not accept prompts in its web address. " +
                "Home Bar will open the correct chat page; press Ctrl+V there, then send.",
                "Home Bar",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        var url = supportsPromptLinks
            ? template.Replace("{query}", encoded, StringComparison.OrdinalIgnoreCase)
            : template;
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        DialogResult = true;
    }

    private void SelectProvider(string provider)
    {
        foreach (ComboBoxItem item in ProviderBox.Items)
            if (string.Equals(item.Content?.ToString(), provider, StringComparison.OrdinalIgnoreCase))
                ProviderBox.SelectedItem = item;
        ProviderBox.SelectedIndex = ProviderBox.SelectedIndex < 0 ? 0 : ProviderBox.SelectedIndex;
    }
}
