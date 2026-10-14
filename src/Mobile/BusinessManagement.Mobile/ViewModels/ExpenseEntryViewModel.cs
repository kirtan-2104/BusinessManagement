using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BusinessManagement.Mobile.Models;
using BusinessManagement.Mobile.Services;

namespace BusinessManagement.Mobile.ViewModels;

public partial class ExpenseEntryViewModel : BaseViewModel
{
    private readonly IExpenseService _expenseService;
    private readonly IAuthService _authService;

    public ObservableCollection<BranchLookupItem> Branches { get; } = new();
    public ObservableCollection<ExpenseCategoryLookupDto> Categories { get; } = new();

    public List<string> PaymentMethodNames { get; } = new()
    {
        "Bank Transfer",
        "Cash",
        "UPI",
        "Card",
        "Cheque"
    };

    [ObservableProperty]
    private BranchLookupItem? _selectedBranch;

    [ObservableProperty]
    private ExpenseCategoryLookupDto? _selectedCategory;

    [ObservableProperty]
    private decimal _amount;

    [ObservableProperty]
    private int _selectedPaymentMethodIndex = 1; // Default: Cash

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private string _payee = string.Empty;

    [ObservableProperty]
    private string _referenceNumber = string.Empty;

    public ExpenseEntryViewModel(
        IExpenseService expenseService,
        IAuthService authService)
    {
        _expenseService = expenseService;
        _authService = authService;
        Title = "Record Expense";
    }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        if (Branches.Count > 0 && Categories.Count > 0) return;

        try
        {
            IsBusy = true;
            var branches = await _expenseService.GetBranchesAsync();
            Branches.Clear();
            foreach (var b in branches)
            {
                Branches.Add(b);
            }

            var activeBranchId = await _authService.GetActiveBranchIdAsync();
            if (activeBranchId.HasValue)
            {
                SelectedBranch = Branches.FirstOrDefault(b => b.Id == activeBranchId.Value) ?? Branches.FirstOrDefault();
            }
            else if (Branches.Count > 0)
            {
                SelectedBranch = Branches[0];
            }

            var categories = await _expenseService.GetCategoriesAsync();
            Categories.Clear();
            foreach (var c in categories)
            {
                Categories.Add(c);
            }
            if (Categories.Count > 0)
            {
                SelectedCategory = Categories[0];
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SubmitExpenseAsync()
    {
        if (IsBusy) return;

        if (SelectedBranch == null)
        {
            await Shell.Current.DisplayAlertAsync("Select Branch", "Please select a branch.", "OK");
            return;
        }

        if (SelectedCategory == null)
        {
            await Shell.Current.DisplayAlertAsync("Select Category", "Please select an expense category.", "OK");
            return;
        }

        if (Amount <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Invalid Amount", "Amount must be greater than zero.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(Description))
        {
            await Shell.Current.DisplayAlertAsync("Description Required", "Please provide an expense description.", "OK");
            return;
        }

        try
        {
            IsBusy = true;
            var methodVal = SelectedPaymentMethodIndex + 1;

            var dto = new CreateExpenseDto
            {
                BranchId = SelectedBranch.Id,
                ExpenseCategoryId = SelectedCategory.Id,
                ExpenseDate = DateTime.UtcNow,
                Amount = Amount,
                PaymentMethod = methodVal,
                Currency = "INR",
                Description = Description.Trim(),
                Payee = string.IsNullOrWhiteSpace(Payee) ? null : Payee.Trim(),
                ReferenceNumber = string.IsNullOrWhiteSpace(ReferenceNumber) ? null : ReferenceNumber.Trim()
            };

            var res = await _expenseService.CreateExpenseAsync(dto);
            if (res.Success && res.Data != null)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Expense Logged",
                    $"Expense voucher #{res.Data.VoucherNumber} for ₹{res.Data.Amount:N2} recorded successfully!",
                    "OK");

                Amount = 0;
                Description = string.Empty;
                Payee = string.Empty;
                ReferenceNumber = string.Empty;
                await Shell.Current.GoToAsync("//DashboardPage");
            }
            else
            {
                var err = res.Errors?.FirstOrDefault()?.Message ?? "Failed to log expense voucher.";
                await Shell.Current.DisplayAlertAsync("Submission Failed", err, "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
