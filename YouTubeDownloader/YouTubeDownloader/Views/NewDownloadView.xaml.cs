using System.Windows;
using System.Windows.Controls;

namespace YouTubeDownloader.Views;

public partial class NewDownloadView : UserControl
{
    public NewDownloadView()
    {
        InitializeComponent();
    }

    private void OnBulkTextDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.UnicodeText) || e.Data.GetDataPresent(DataFormats.Text))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    private void OnBulkTextDrop(object sender, DragEventArgs e)
    {
        var text = e.Data.GetData(DataFormats.UnicodeText) as string
                   ?? e.Data.GetData(DataFormats.Text) as string;

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (sender is TextBox box)
        {
            var existing = box.Text ?? string.Empty;
            var separator = string.IsNullOrWhiteSpace(existing) || existing.EndsWith('\n')
                ? string.Empty
                : Environment.NewLine;

            box.Text = $"{existing}{separator}{text.Trim()}{Environment.NewLine}";
            box.CaretIndex = box.Text.Length;
            e.Handled = true;
        }
    }
}
