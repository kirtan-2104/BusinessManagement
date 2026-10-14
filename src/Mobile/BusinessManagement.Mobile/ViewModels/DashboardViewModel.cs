using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BusinessManagement.Mobile.Models;
using BusinessManagement.Mobile.Services;
using BusinessManagement.Mobile.Views;

namespace BusinessManagement.Mobile.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly IDashboardService _dashboardService;
    private readonly IAuthService _authService;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private string _userName = "User";

    [ObservableProperty]
    private string _tenantId = string.Empty;

    [ObservableProperty]
    private decimal _totalRevenue;

    [ObservableProperty]
    private decimal _totalReceivables;

    [ObservableProperty]
    private decimal _totalPayables;

    [ObservableProperty]
    private decimal _grossProfit;

    [ObservableProperty]
    private decimal _profitMargin;

    [ObservableProperty]
    private decimal _totalExpenses;

    [ObservableProperty]
    private int _lowStockCount;

    public ObservableCollection<MobileLowStockAlert> LowStockAlerts { get; } = new();

    public DashboardViewModel(
        IDashboardService dashboardService,
        IAuthService authService,
        IServiceProvider serviceProvider)
    {
        _dashboardService = dashboardService;
        _authService = authService;
        _serviceProvider = serviceProvider;
        Title = "Executive Command";
    }

    [RelayCommand]
    public async Task LoadDashboardAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            var profile = await _authService.GetUserProfileAsync();
            if (profile != null)
            {
                UserName = profile.FullName;
                TenantId = profile.TenantId.ToString()[..8];
            }

            var summary = await _dashboardService.GetDashboardSummaryAsync();
            if (summary != null)
            {
                TotalRevenue = summary.Kpis.TotalRevenue;
                TotalReceivables = summary.Kpis.TotalReceivables;
                TotalPayables = summary.Kpis.TotalPayables;
                GrossProfit = summary.Kpis.GrossProfit;
                ProfitMargin = summary.Kpis.GrossProfitMarginPercent;
                TotalExpenses = summary.Kpis.TotalExpenses;
                LowStockCount = summary.LowStockAlerts.Count;

                LowStockAlerts.Clear();
                foreach (var alert in summary.LowStockAlerts.Take(5))
                {
                    LowStockAlerts.Add(alert);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load mobile dashboard: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task NavigateToStockLookupAsync()
    {
        await Shell.Current.GoToAsync("//StockLookupPage");
    }

    [RelayCommand]
    private async Task NavigateToQuickSaleAsync()
    {
        await Shell.Current.GoToAsync("//QuickSalePage");
    }

    [RelayCommand]
    private async Task NavigateToCustomerReceiptAsync()
    {
        await Shell.Current.GoToAsync("//CustomerReceiptPage");
    }

    [RelayCommand]
    private async Task NavigateToExpenseEntryAsync()
    {
        await Shell.Current.GoToAsync("//ExpenseEntryPage");
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        var confirm = await Shell.Current.DisplayAlertAsync("Confirm Logout", "Are you sure you want to sign out?", "Sign Out", "Cancel");
        if (confirm)
        {
            await _authService.LogoutAsync();
            if (Application.Current != null)
            {
                var loginPage = _serviceProvider.GetRequiredService<LoginPage>();
                Application.Current.Windows[0].Page = loginPage;
            }
        }
    }
}
