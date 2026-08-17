using System.ComponentModel;
using System.Windows;
namespace MT7921Guardian.UI;
public partial class MainWindow : Window
{
    public MainWindow(DashboardViewModel viewModel) { InitializeComponent(); DataContext = viewModel; }
    protected override void OnClosing(CancelEventArgs e) { e.Cancel = true; Hide(); }
}
