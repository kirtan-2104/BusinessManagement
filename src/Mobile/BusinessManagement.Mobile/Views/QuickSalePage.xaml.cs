using BusinessManagement.Mobile.ViewModels;

namespace BusinessManagement.Mobile.Views;

public partial class QuickSalePage : ContentPage
{
    private readonly QuickSaleViewModel _viewModel;

    public QuickSalePage(QuickSaleViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
