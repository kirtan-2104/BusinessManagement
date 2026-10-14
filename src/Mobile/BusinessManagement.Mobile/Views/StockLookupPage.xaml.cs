using BusinessManagement.Mobile.ViewModels;

namespace BusinessManagement.Mobile.Views;

public partial class StockLookupPage : ContentPage
{
    private readonly StockLookupViewModel _viewModel;

    public StockLookupPage(StockLookupViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.Products.Count == 0)
        {
            await _viewModel.SearchAsync();
        }
    }
}
