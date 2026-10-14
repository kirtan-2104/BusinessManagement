using System.Net.Http.Headers;
using BusinessManagement.Mobile.Helpers;

namespace BusinessManagement.Mobile.Services;

public class ApiAuthenticationHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            var token = await SecureStorage.Default.GetAsync(Constants.AccessTokenKey);
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
        catch
        {
            // SecureStorage may fail if not supported or hardware locked; proceed unauthenticated
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
