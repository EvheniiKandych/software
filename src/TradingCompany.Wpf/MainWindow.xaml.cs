using System.Windows;
using TradingCompany.Wpf.ViewModels;

namespace TradingCompany.Wpf;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
