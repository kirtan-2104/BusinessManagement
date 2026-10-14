using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BusinessManagement.Mobile.Models;
using BusinessManagement.Mobile.Services;

namespace BusinessManagement.Mobile.ViewModels;

public partial class StockLookupViewModel : BaseViewModel
{
    private readonly IStockService _stockService;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    public ObservableCollection<ProductLookupItem> Products { get; } = new();

    public StockLookupViewModel(IStockService stockService)
    {
        _stockService = stockService;
        Title = "Stock & Catalog";
    }

    [RelayCommand]
    public async Task SearchAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            var results = await _stockService.SearchProductsAsync(SearchQuery);

            Products.Clear();
            foreach (var item in results)
            {
                Products.Add(item);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Search Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
