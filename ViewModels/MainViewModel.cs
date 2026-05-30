using System.Collections.ObjectModel;
using System.Windows.Input;
using ExpenseTracker.Data;
using ExpenseTracker.Helpers;
using ExpenseTracker.Models;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace ExpenseTracker.ViewModels;

public class MonthItem
{
    public int Value { get; set; }
    public string Name { get; set; } = "";
}

public class CategorySummary
{
    public string Category { get; set; } = "";
    public decimal Total { get; set; }
    public decimal Percentage { get; set; }
    public string Color { get; set; } = "";
}

public class MainViewModel : BaseViewModel
{
    private readonly DatabaseService _db = new();
    private List<Expense> _allExpenses = new();

    private string _currentPage = "Dashboard";
    public string CurrentPage
    {
        get => _currentPage;
        set
        {
            Set(ref _currentPage, value);
            OnPropertyChanged(nameof(IsDashboard));
            OnPropertyChanged(nameof(IsExpenses));
            OnPropertyChanged(nameof(IsReports));
        }
    }
    public bool IsDashboard => CurrentPage == "Dashboard";
    public bool IsExpenses  => CurrentPage == "Expenses";
    public bool IsReports   => CurrentPage == "Reports";

    private ObservableCollection<Expense> _expenses = new();
    public ObservableCollection<Expense> Expenses { get => _expenses; set => Set(ref _expenses, value); }

    private ObservableCollection<Expense> _recentExpenses = new();
    public ObservableCollection<Expense> RecentExpenses { get => _recentExpenses; set => Set(ref _recentExpenses, value); }

    private ObservableCollection<CategorySummary> _categorySummaries = new();
    public ObservableCollection<CategorySummary> CategorySummaries { get => _categorySummaries; set => Set(ref _categorySummaries, value); }

    private string _searchText = "";
    public string SearchText { get => _searchText; set { Set(ref _searchText, value); ApplyFilters(); } }

    private string _selectedFilterCategory = "All Categories";
    public string SelectedFilterCategory { get => _selectedFilterCategory; set { Set(ref _selectedFilterCategory, value); ApplyFilters(); } }

    private int _selectedYear;
    public int SelectedYear { get => _selectedYear; set { Set(ref _selectedYear, value); ApplyFilters(); RefreshCharts(); } }

    private int _selectedMonth = 0;
    public int SelectedMonth { get => _selectedMonth; set { Set(ref _selectedMonth, value); ApplyFilters(); RefreshCharts(); } }

    private decimal _totalAllTime;
    public decimal TotalAllTime { get => _totalAllTime; set => Set(ref _totalAllTime, value); }

    private decimal _totalThisMonth;
    public decimal TotalThisMonth { get => _totalThisMonth; set => Set(ref _totalThisMonth, value); }

    private decimal _totalThisYear;
    public decimal TotalThisYear { get => _totalThisYear; set => Set(ref _totalThisYear, value); }

    private decimal _totalToday;
    public decimal TotalToday { get => _totalToday; set => Set(ref _totalToday, value); }

    private int _expenseCount;
    public int ExpenseCount { get => _expenseCount; set => Set(ref _expenseCount, value); }

    private string _topCategory = "—";
    public string TopCategory { get => _topCategory; set => Set(ref _topCategory, value); }

    private IEnumerable<ISeries> _pieSeries = Enumerable.Empty<ISeries>();
    public IEnumerable<ISeries> PieSeries { get => _pieSeries; set => Set(ref _pieSeries, value); }

    private IEnumerable<ISeries> _barSeries = Enumerable.Empty<ISeries>();
    public IEnumerable<ISeries> BarSeries { get => _barSeries; set => Set(ref _barSeries, value); }

    private IEnumerable<Axis> _xAxes = new[] { new Axis() };
    public IEnumerable<Axis> XAxes { get => _xAxes; set => Set(ref _xAxes, value); }

    private IEnumerable<Axis> _yAxes = new[] { new Axis() };
    public IEnumerable<Axis> YAxes { get => _yAxes; set => Set(ref _yAxes, value); }

    public static readonly List<string> Categories = new()
    {
        "Food & Dining", "Transportation", "Shopping", "Entertainment",
        "Healthcare", "Education", "Bills & Utilities", "Housing", "Travel", "Other"
    };

    public List<string> FilterCategories => new List<string> { "All Categories" }.Concat(Categories).ToList();

    private List<int> _years = new();
    public List<int> Years { get => _years; set => Set(ref _years, value); }

    public List<MonthItem> MonthItems { get; } = new()
    {
        new() { Value = 0,  Name = "All Months"  }, new() { Value = 1,  Name = "January"   },
        new() { Value = 2,  Name = "February"    }, new() { Value = 3,  Name = "March"      },
        new() { Value = 4,  Name = "April"       }, new() { Value = 5,  Name = "May"        },
        new() { Value = 6,  Name = "June"        }, new() { Value = 7,  Name = "July"       },
        new() { Value = 8,  Name = "August"      }, new() { Value = 9,  Name = "September"  },
        new() { Value = 10, Name = "October"     }, new() { Value = 11, Name = "November"   },
        new() { Value = 12, Name = "December"    },
    };

    public string TodayDisplay => DateTime.Now.ToString("dddd, MMMM dd, yyyy");

    public ICommand NavigateCommand    { get; }
    public ICommand AddExpenseCommand  { get; }
    public ICommand EditExpenseCommand { get; }
    public ICommand DeleteExpenseCommand { get; }

    public event Action<Expense?>? OpenAddEditDialog;

    private static readonly string[] ChartColors =
    {
        "#7C3AED", "#10B981", "#F59E0B", "#EF4444", "#3B82F6",
        "#EC4899", "#14B8A6", "#F97316", "#8B5CF6", "#06B6D4"
    };

    public MainViewModel()
    {
        _selectedYear = DateTime.Now.Year;

        NavigateCommand      = new RelayCommand(p => CurrentPage = p?.ToString() ?? "Dashboard");
        AddExpenseCommand    = new RelayCommand(_ => OpenAddEditDialog?.Invoke(null));
        EditExpenseCommand   = new RelayCommand(p => OpenAddEditDialog?.Invoke(p as Expense));
        DeleteExpenseCommand = new RelayCommand(p =>
        {
            if (p is Expense e) { _db.Delete(e.Id); Refresh(); }
        });

        Refresh();
    }

    public void Refresh()
    {
        _allExpenses = _db.GetAll();
        UpdateYears();
        ApplyFilters();
        UpdateSummary();
        RefreshCharts();
        RecentExpenses = new ObservableCollection<Expense>(_allExpenses.Take(5));
    }

    public void SaveExpense(Expense e)
    {
        if (e.Id == 0) _db.Add(e);
        else           _db.Update(e);
        Refresh();
    }

    private void UpdateYears()
    {
        var years = _allExpenses.Select(e => e.Date.Year).Distinct().OrderByDescending(y => y).ToList();
        if (!years.Contains(DateTime.Now.Year)) years.Insert(0, DateTime.Now.Year);
        Years = years;
    }

    private void ApplyFilters()
    {
        var f = _allExpenses.AsEnumerable();

        if (_selectedYear > 0)
            f = f.Where(e => e.Date.Year == _selectedYear);
        if (_selectedMonth > 0)
            f = f.Where(e => e.Date.Month == _selectedMonth);
        if (_selectedFilterCategory != "All Categories")
            f = f.Where(e => e.Category == _selectedFilterCategory);
        if (!string.IsNullOrWhiteSpace(_searchText))
            f = f.Where(e =>
                e.Description.Contains(_searchText, StringComparison.OrdinalIgnoreCase) ||
                e.Category.Contains(_searchText, StringComparison.OrdinalIgnoreCase) ||
                e.Amount.ToString("F2").Contains(_searchText));

        var result = f.OrderByDescending(e => e.Date).ToList();
        Expenses     = new ObservableCollection<Expense>(result);
        ExpenseCount = result.Count;
    }

    private void UpdateSummary()
    {
        TotalAllTime    = _allExpenses.Sum(e => e.Amount);
        TotalThisMonth  = _allExpenses.Where(e => e.Date.Year == DateTime.Now.Year && e.Date.Month == DateTime.Now.Month).Sum(e => e.Amount);
        TotalThisYear   = _allExpenses.Where(e => e.Date.Year == DateTime.Now.Year).Sum(e => e.Amount);
        TotalToday      = _allExpenses.Where(e => e.Date.Date == DateTime.Today).Sum(e => e.Amount);
        TopCategory     = _allExpenses.GroupBy(e => e.Category).OrderByDescending(g => g.Sum(e => e.Amount)).FirstOrDefault()?.Key ?? "—";
    }

    private void RefreshCharts()
    {
        var data = _allExpenses.Where(e => e.Date.Year == _selectedYear).ToList();
        if (_selectedMonth > 0) data = data.Where(e => e.Date.Month == _selectedMonth).ToList();

        var groups = data
            .GroupBy(e => e.Category)
            .Select((g, i) => new { g.Key, Total = (double)g.Sum(e => e.Amount), Index = i })
            .Where(x => x.Total > 0)
            .OrderByDescending(x => x.Total)
            .ToList();

        var grandTotal = groups.Sum(x => x.Total);

        PieSeries = groups.Select((g, i) => (ISeries)new PieSeries<double>
        {
            Values  = new[] { g.Total },
            Name    = g.Key,
            Fill    = new SolidColorPaint(SKColor.Parse(ChartColors[i % ChartColors.Length])),
        }).ToList();

        CategorySummaries = new ObservableCollection<CategorySummary>(
            groups.Select((g, i) => new CategorySummary
            {
                Category   = g.Key,
                Total      = (decimal)g.Total,
                Percentage = grandTotal > 0 ? Math.Round((decimal)(g.Total / grandTotal * 100), 1) : 0,
                Color      = ChartColors[i % ChartColors.Length],
            }));

        var monthlyTotals = Enumerable.Range(1, 12)
            .Select(m => (double)data.Where(e => e.Date.Month == m).Sum(e => e.Amount))
            .ToArray();

        BarSeries = new[]
        {
            new ColumnSeries<double>
            {
                Name   = $"{_selectedYear} Expenses",
                Values = monthlyTotals,
                Fill   = new SolidColorPaint(SKColor.Parse("#7C3AED")),
                Rx = 4, Ry = 4,
            }
        };

        XAxes = new[]
        {
            new Axis
            {
                Labels       = new[] { "Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec" },
                LabelsPaint  = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#1F2937")) { StrokeThickness = 1 },
                TextSize     = 11,
            }
        };

        YAxes = new[]
        {
            new Axis
            {
                LabelsPaint  = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#1F2937")) { StrokeThickness = 1 },
                Labeler      = v => $"${v:F0}",
                TextSize     = 11,
            }
        };
    }
}
