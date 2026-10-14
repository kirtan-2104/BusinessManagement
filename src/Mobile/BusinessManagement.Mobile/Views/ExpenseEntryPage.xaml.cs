using BusinessManagement.Mobile.ViewModels;

namespace BusinessManagement.Mobile.Views;

public partial class ExpenseEntryPage : ContentPage
{
    private readonly ExpenseEntryViewModel _viewModel;

    public ExpenseEntryPage(ExpenseEntryViewModel viewModel)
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
