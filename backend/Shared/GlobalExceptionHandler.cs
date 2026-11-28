using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Shared;

/// <summary>
/// Converte exceções não tratadas em respostas ProblemDetails (RFC 9457),
/// registrando o detalhe completo no log e sem expor mensagens internas ao cliente.
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, titulo) = exception switch
        {
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } }
                => (StatusCodes.Status409Conflict, "Registro duplicado."),
            DbUpdateException { InnerException: SqlException { Number: 547 } }
                => (StatusCodes.Status409Conflict, "A operação viola uma regra de integridade dos dados."),
            HttpRequestException
                => (StatusCodes.Status503ServiceUnavailable, "Um serviço necessário não está disponível no momento."),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno. Tente novamente mais tarde.")
        };

        if (status >= 500)
            logger.LogError(exception, "Erro não tratado em {Metodo} {Caminho}", httpContext.Request.Method, httpContext.Request.Path);
        else
            logger.LogWarning(exception, "Requisição recusada em {Metodo} {Caminho}", httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = titulo }
        });
    }
}
