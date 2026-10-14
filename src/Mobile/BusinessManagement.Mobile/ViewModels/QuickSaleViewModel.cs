using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BusinessManagement.Mobile.Models;
using BusinessManagement.Mobile.Services;

namespace BusinessManagement.Mobile.ViewModels;

public partial class QuickSaleViewModel : BaseViewModel
{
    private readonly ISalesService _salesService;
    private readonly IStockService _stockService;
    private readonly IAuthService _authService;

    public ObservableCollection<CustomerLookupItem> Customers { get; } = new();
    public ObservableCollection<ProductLookupItem> AvailableProducts { get; } = new();
    public ObservableCollection<SaleOrderItemDto> Items { get; } = new();

    [ObservableProperty]
    private CustomerLookupItem? _selectedCustomer;

    [ObservableProperty]
    private ProductLookupItem? _selectedProduct;

    [ObservableProperty]
    private decimal _quantity = 1;

    [ObservableProperty]
    private decimal _unitPrice;

    [ObservableProperty]
    private decimal _discountPercent;

    [ObservableProperty]
    private decimal _taxPercent = 18;

    [ObservableProperty]
    private decimal _subtotal;

    [ObservableProperty]
    private decimal _totalTax;

    [ObservableProperty]
    private decimal _grandTotal;

    [ObservableProperty]
    private string _notes = string.Empty;

    public QuickSaleViewModel(
        ISalesService salesService,
        IStockService stockService,
        IAuthService authService)
    {
        _salesService = salesService;
        _stockService = stockService;
        _authService = authService;
        Title = "Quick Field Sale";
    }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        if (Customers.Count > 0 && AvailableProducts.Count > 0) return;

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

            var products = await _stockService.SearchProductsAsync();
            AvailableProducts.Clear();
            foreach (var p in products)
            {
                AvailableProducts.Add(p);
            }
            if (AvailableProducts.Count > 0)
            {
                SelectedProduct = AvailableProducts[0];
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Initialization Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedProductChanged(ProductLookupItem? value)
    {
        if (value != null)
        {
            UnitPrice = value.SellingPrice;
            TaxPercent = value.GstRatePercent > 0 ? value.GstRatePercent : 18;
        }
    }

    [RelayCommand]
    private async Task AddItemAsync()
    {
        if (SelectedProduct == null)
        {
            await Shell.Current.DisplayAlertAsync("Select Product", "Please select a product first.", "OK");
            return;
        }

        if (Quantity <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Invalid Quantity", "Quantity must be greater than zero.", "OK");
            return;
        }

        var item = new SaleOrderItemDto
        {
            ProductId = SelectedProduct.Id,
            ProductName = SelectedProduct.Name,
            OrderedQty = Quantity,
            UnitCode = SelectedProduct.BaseUnitCode,
            UnitPrice = UnitPrice,
            DiscountPercent = DiscountPercent,
            TaxPercent = TaxPercent
        };

        Items.Add(item);
        RecalculateTotals();

        // Reset item fields
        Quantity = 1;
        DiscountPercent = 0;
    }

    [RelayCommand]
    private void RemoveItem(SaleOrderItemDto item)
    {
        if (Items.Contains(item))
        {
            Items.Remove(item);
            RecalculateTotals();
        }
    }

    private void RecalculateTotals()
    {
        Subtotal = Items.Sum(i => i.LineSubtotal);
        TotalTax = Items.Sum(i => i.LineTax);
        GrandTotal = Items.Sum(i => i.LineTotal);
    }

    [RelayCommand]
    private async Task SubmitOrderAsync()
    {
        if (IsBusy) return;

        if (SelectedCustomer == null)
        {
            await Shell.Current.DisplayAlertAsync("Missing Customer", "Please select a customer.", "OK");
            return;
        }

        if (Items.Count == 0)
        {
            await Shell.Current.DisplayAlertAsync("Cart Empty", "Please add at least one line item to the order.", "OK");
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

            var dto = new CreateSaleOrderDto
            {
                BranchId = branchId.Value,
                CustomerId = SelectedCustomer.Id,
                OrderDate = DateTime.UtcNow,
                DeliveryDate = DateTime.UtcNow.AddDays(2),
                Currency = "INR",
                Notes = string.IsNullOrWhiteSpace(Notes) ? "Created from mobile field app" : Notes.Trim(),
                Items = Items.ToList()
            };

            var res = await _salesService.CreateSalesOrderAsync(dto);
            if (res.Success && res.Data != null)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Order Created",
                    $"Sales Order #{res.Data.OrderNumber} created successfully! Total: ₹{res.Data.TotalAmount:N2}",
                    "OK");

                Items.Clear();
                RecalculateTotals();
                Notes = string.Empty;
                await Shell.Current.GoToAsync("//DashboardPage");
            }
            else
            {
                var error = res.Errors?.FirstOrDefault()?.Message ?? "Failed to create sales order.";
                await Shell.Current.DisplayAlertAsync("Order Failed", error, "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Submission Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
