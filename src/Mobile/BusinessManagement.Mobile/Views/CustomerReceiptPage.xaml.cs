using BusinessManagement.Mobile.ViewModels;

namespace BusinessManagement.Mobile.Views;

public partial class CustomerReceiptPage : ContentPage
{
    private readonly CustomerReceiptViewModel _viewModel;

    public CustomerReceiptPage(CustomerReceiptViewModel viewModel)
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
