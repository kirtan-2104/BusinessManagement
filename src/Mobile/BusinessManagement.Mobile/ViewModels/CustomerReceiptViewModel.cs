using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BusinessManagement.Mobile.Models;
using BusinessManagement.Mobile.Services;

namespace BusinessManagement.Mobile.ViewModels;

public partial class CustomerReceiptViewModel : BaseViewModel
{
    private readonly ISalesService _salesService;
    private readonly IPaymentService _paymentService;
    private readonly IAuthService _authService;

    public ObservableCollection<CustomerLookupItem> Customers { get; } = new();

    public List<string> PaymentMethodNames { get; } = new()
    {
        "Bank Transfer (NEFT/RTGS/IMPS)",
        "Cash",
        "Cheque",
        "UPI"
    };

    [ObservableProperty]
    private CustomerLookupItem? _selectedCustomer;

    [ObservableProperty]
    private decimal _amount;

    [ObservableProperty]
    private int _selectedPaymentMethodIndex = 0; // Default: BankTransfer

    [ObservableProperty]
    private string _referenceNumber = string.Empty;

    [ObservableProperty]
    private string _notes = string.Empty;

    public CustomerReceiptViewModel(
        ISalesService salesService,
        IPaymentService paymentService,
        IAuthService authService)
    {
        _salesService = salesService;
        _paymentService = paymentService;
        _authService = authService;
        Title = "Collect Receipt";
    }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        if (Customers.Count > 0) return;

        try
        {
            IsBusy = true;
            var customers = await _salesService.GetCustomersAsync();
            Customers.Clear();
            foreach (var c in customers)
            {
                Customers.Add(c);
            }
            if (Customers.Count > 0)
            {
                SelectedCustomer = Customers[0];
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
    private async Task SubmitReceiptAsync()
    {
        if (IsBusy) return;

        if (SelectedCustomer == null)
        {
            await Shell.Current.DisplayAlertAsync("Missing Customer", "Please select a customer.", "OK");
            return;
        }

        if (Amount <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Invalid Amount", "Please enter a valid receipt amount greater than zero.", "OK");
            return;
        }

        try
        {
            IsBusy = true;
            var branchId = await _authService.GetActiveBranchIdAsync();
            if (!branchId.HasValue)
            {
                await Shell.Current.DisplayAlertAsync("Error", "No active operating branch configured for current user.", "OK");
                return;
            }

            var methodVal = SelectedPaymentMethodIndex + 1; // 1-based enum

            var dto = new CreateCustomerReceiptDto
            {
                BranchId = branchId.Value,
                CustomerId = SelectedCustomer.Id,
                ReceiptDate = DateTime.UtcNow,
                Amount = Amount,
                PaymentMethod = methodVal,
                Currency = "INR",
                ReferenceNumber = string.IsNullOrWhiteSpace(ReferenceNumber) ? null : ReferenceNumber.Trim(),
                Notes = string.IsNullOrWhiteSpace(Notes) ? "Recorded from mobile app" : Notes.Trim()
            };

            var res = await _paymentService.CreateReceiptAsync(dto);
            if (res.Success && res.Data != null)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Receipt Recorded",
                    $"Receipt #{res.Data.ReceiptNumber} for ₹{res.Data.Amount:N2} captured successfully!",
                    "OK");

                Amount = 0;
                ReferenceNumber = string.Empty;
                Notes = string.Empty;
                await Shell.Current.GoToAsync("//DashboardPage");
            }
            else
            {
                var err = res.Errors?.FirstOrDefault()?.Message ?? "Failed to record customer receipt.";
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
