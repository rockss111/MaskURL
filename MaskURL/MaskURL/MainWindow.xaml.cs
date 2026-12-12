using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using MaskURL.Core;
using Microsoft.Win32;

namespace MaskURLTool
{
    public partial class MainWindow : Window
    {
        private ToolSettings settings = new ToolSettings();
        private LinkBatch? lastBatch;

        public MainWindow()
        {
            InitializeComponent();
            settings = new ToolSettingsStore().Load();
            txtMaskHost.Text = settings.MaskHost;
            // A changed Original URL makes every displayed batch link point at the old target.
            txtOriginal.TextChanged += (_, _) => InvalidateBatch();
        }

        private void btnSaveMaskHost_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var updated = settings with { MaskHost = txtMaskHost.Text.Trim() };
                MaskedUrlGenerator.ValidateMaskHost(updated.MaskHost);
                new ToolSettingsStore().Save(updated);
                settings = updated;
                InvalidateBatch();
                MessageBox.Show("Mask host saved.", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (ArgumentException ex)
            {
                ShowInputError(ex);
            }
            catch (IOException ex)
            {
                MessageBox.Show($"Could not save settings next to the executable.\n\n{ex.Message}", "Save failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                txtOutput.Text = MaskedUrlGenerator.Generate(txtOriginal.Text, settings.MaskHost);
            }
            catch (ArgumentException ex)
            {
                ShowInputError(ex);
            }
        }

        private void btnGenerateBatch_Click(object sender, RoutedEventArgs e)
        {
            InvalidateBatch();
            try
            {
                var batch = MaskedUrlGenerator.GenerateBatch(
                    txtOriginal.Text, txtRecipients.Text.Split('\n'), settings.MaskHost);

                if (batch.Links.Count == 0 && batch.Rejected.Count == 0)
                {
                    MessageBox.Show("Enter at least one recipient email address — one per line.", "No recipients", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                lastBatch = batch;
                gridBatch.ItemsSource = batch.Links;
                lstRejected.ItemsSource = batch.Rejected;
                lstRejected.Visibility = batch.Rejected.Count == 0
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
            catch (ArgumentException ex)
            {
                ShowInputError(ex);
            }
        }

        private void btnCopyRow_Click(object sender, RoutedEventArgs e) =>
            CopyFromRow(sender, link => link.MaskedUrl);

        private void btnCopyRowHtml_Click(object sender, RoutedEventArgs e) =>
            CopyFromRow(sender, link => link.ToEmailSnippet(txtDisplayText.Text).Html);

        private void btnCopyRowText_Click(object sender, RoutedEventArgs e) =>
            CopyFromRow(sender, link => link.ToEmailSnippet(txtDisplayText.Text).PlainText);

        private void CopyFromRow(object sender, Func<BatchLink, string> part)
        {
            if (sender is FrameworkElement element && element.DataContext is BatchLink link)
            {
                CopyToClipboard(part(link));
            }
        }

        private void btnCopyList_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetBatchPlainList(out string plainList)) return;
            CopyToClipboard(plainList);
        }

        private void btnExportList_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetBatchPlainList(out string plainList)) return;

            var dialog = new SaveFileDialog
            {
                Title = "Export batch as plain list",
                Filter = "Text file (*.txt)|*.txt",
                FileName = "maskurl-batch.txt",
            };
            if (dialog.ShowDialog() != true) return;

            try
            {
                File.WriteAllText(dialog.FileName, plainList + Environment.NewLine);
            }
            catch (IOException ex)
            {
                MessageBox.Show($"Could not write the exported list.\n\n{ex.Message}", "Export failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Drops the displayed batch so Copy/Export can never hand out URLs from a superseded run:
        /// after an input edit, after a saved Mask host change, and before every new generation.
        /// </summary>
        private void InvalidateBatch()
        {
            lastBatch = null;
            gridBatch.ItemsSource = null;
            lstRejected.ItemsSource = null;
            lstRejected.Visibility = Visibility.Collapsed;
        }

        private bool TryGetBatchPlainList(out string plainList)
        {
            if (lastBatch is null || lastBatch.Links.Count == 0)
            {
                MessageBox.Show("Generate a batch first — there are no Masked URLs to export.", "No batch yet", MessageBoxButton.OK, MessageBoxImage.Warning);
                plainList = string.Empty;
                return false;
            }

            plainList = lastBatch.ToPlainList();
            return true;
        }

        private static void CopyToClipboard(string text)
        {
            try
            {
                Clipboard.SetText(text);
            }
            catch (Exception ex) when (ex is COMException or InvalidOperationException)
            {
                MessageBox.Show($"The clipboard is busy — try again in a moment.\n\n{ex.Message}", "Copy failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static void ShowInputError(ArgumentException ex)
        {
            MessageBox.Show(ex.Message, "Check your input", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
