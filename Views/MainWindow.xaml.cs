using System.Windows;
using ExpenseTracker.Models;
using ExpenseTracker.ViewModels;

namespace ExpenseTracker.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;
        _viewModel.OpenAddEditDialog += OnOpenAddEditDialog;
    }

    private void OnOpenAddEditDialog(Expense? expense)
    {
        var dialog = new AddEditExpenseWindow(expense);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true)
        {
            _viewModel.SaveExpense(dialog.Expense);
        }
    }
}
