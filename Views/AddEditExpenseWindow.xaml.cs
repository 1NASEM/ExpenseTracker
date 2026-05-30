using System.Windows;
using ExpenseTracker.Models;
using ExpenseTracker.ViewModels;

namespace ExpenseTracker.Views;

public partial class AddEditExpenseWindow : Window
{
    public Expense Expense { get; private set; }

    public AddEditExpenseWindow(Expense? expense = null)
    {
        InitializeComponent();

        CategoryComboBox.ItemsSource = MainViewModel.Categories;

        if (expense != null)
        {
            TitleText.Text = "Edit Expense";
            Expense = new Expense
            {
                Id = expense.Id,
                Amount = expense.Amount,
                Date = expense.Date,
                Category = expense.Category,
                Description = expense.Description
            };
        }
        else
        {
            TitleText.Text = "Add Expense";
            Expense = new Expense { Date = DateTime.Today };
        }

        DataContext = Expense;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Expense.Category))
        {
            MessageBox.Show("Please select a category.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (Expense.Amount <= 0)
        {
            MessageBox.Show("Please enter a valid amount greater than 0.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
