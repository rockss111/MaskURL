using System;
using System.Windows;
using MaskURL.Core;

namespace MaskURLTool
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                txtOutput.Text = MaskedUrlGenerator.Generate(txtOriginal.Text);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Check your input", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
