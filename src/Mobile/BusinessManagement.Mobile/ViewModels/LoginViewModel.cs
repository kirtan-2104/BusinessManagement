using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BusinessManagement.Mobile.Services;

namespace BusinessManagement.Mobile.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly IAuthService _authService;

    [ObservableProperty]
    private string _email = "admin@tradingco.com";

    [ObservableProperty]
    private string _password = "Password123!";

    [ObservableProperty]
    private string _tenantCode = string.Empty;

    [ObservableProperty]
    private string _apiBaseUrl = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    public LoginViewModel(IAuthService authService)
    {
        _authService = authService;
        Title = "Sign In";
        LoadSettings();
    }

    private async void LoadSettings()
    {
        ApiBaseUrl = await _authService.GetBaseUrlAsync();
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsBusy) return;

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please enter both email and password.";
            HasError = true;
            return;
        }

        try
        {
            IsBusy = true;
            HasError = false;
            ErrorMessage = string.Empty;

            if (!string.IsNullOrWhiteSpace(ApiBaseUrl))
            {
                await _authService.SetBaseUrlAsync(ApiBaseUrl);
            }

            var res = await _authService.LoginAsync(Email, Password, TenantCode);
            if (res.Success && res.Data != null)
            {
                // Navigate to main application shell
                if (Application.Current != null)
                {
                    Application.Current.Windows[0].Page = new AppShell();
                }
            }
            else
            {
                HasError = true;
                ErrorMessage = res.Errors?.FirstOrDefault()?.Message ?? "Invalid credentials. Please verify your email and password.";
            }
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = $"Unable to authenticate: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
