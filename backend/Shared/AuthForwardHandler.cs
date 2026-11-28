using Microsoft.AspNetCore.Http;

namespace Shared;

/// <summary>
/// Copia o cabeçalho Authorization da requisição recebida para as chamadas
/// HTTP feitas a outros serviços, para que elas também passem pelo [Authorize].
/// </summary>
public sealed class AuthForwardHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authorization = accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrEmpty(authorization) && request.Headers.Authorization is null)
            request.Headers.TryAddWithoutValidation("Authorization", authorization);

        return base.SendAsync(request, cancellationToken);
    }
}
