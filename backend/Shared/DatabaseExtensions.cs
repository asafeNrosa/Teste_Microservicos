using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Shared;

public static class DatabaseExtensions
{
    /// <summary>
    /// Aplica as migrations pendentes na inicialização, tentando de novo enquanto
    /// o SQL Server ainda não aceita conexões (comum ao subir com Docker).
    /// </summary>
    public static async Task MigrarBancoAsync<TContext>(this WebApplication app, int tentativas = 20)
        where TContext : DbContext
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Migrations");

        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                await db.Database.MigrateAsync();
                logger.LogInformation("Banco de {Contexto} atualizado.", typeof(TContext).Name);
                return;
            }
            catch (Exception ex) when (tentativa < tentativas)
            {
                logger.LogWarning("Banco indisponível ({Tentativa}/{Total}): {Mensagem}", tentativa, tentativas, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}
