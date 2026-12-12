using System;
using System.IO;
using System.Windows;
using MaskURL.Core;

namespace MaskURLTool
{
    public partial class MainWindow : Window
    {
        private ToolSettings settings = new ToolSettings();

        public MainWindow()
        {
            InitializeComponent();
            settings = new ToolSettingsStore().Load();
            txtMaskHost.Text = settings.MaskHost;
        }

        private void btnSaveMaskHost_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var updated = settings with { MaskHost = txtMaskHost.Text.Trim() };
                MaskedUrlGenerator.ValidateMaskHost(updated.MaskHost);
                new ToolSettingsStore().Save(updated);
                settings = updated;
                MessageBox.Show("Mask host saved.", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Check your input", MessageBoxButton.OK, MessageBoxImage.Warning);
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
                MessageBox.Show(ex.Message, "Check your input", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
