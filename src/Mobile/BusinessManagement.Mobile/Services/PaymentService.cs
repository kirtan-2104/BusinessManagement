using System.Net.Http.Json;
using System.Text.Json;
using BusinessManagement.Mobile.Models;

namespace BusinessManagement.Mobile.Services;

public interface IPaymentService
{
    Task<ApiResponse<CustomerReceiptResultDto>> CreateReceiptAsync(CreateCustomerReceiptDto dto);
}

public class PaymentService : IPaymentService
{
    private readonly HttpClient _httpClient;
    private readonly IAuthService _authService;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public PaymentService(HttpClient httpClient, IAuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    public async Task<ApiResponse<CustomerReceiptResultDto>> CreateReceiptAsync(CreateCustomerReceiptDto dto)
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/api/v1/customer-receipts", dto);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<CustomerReceiptResultDto>>(JsonOptions);
            return result ?? new ApiResponse<CustomerReceiptResultDto> { Success = false };
        }
        catch (Exception ex)
        {
            return new ApiResponse<CustomerReceiptResultDto>
            {
                Success = false,
                Errors = new List<ApiError> { new() { Message = ex.Message } }
            };
        }
    }
}
