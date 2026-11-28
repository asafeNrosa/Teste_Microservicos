using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Shared;

/// <summary>
/// Configuração comum às três APIs: erros padronizados (ProblemDetails),
/// autenticação JWT, health check e repasse do token entre serviços.
/// </summary>
public static class InfraestruturaExtensions
{
    public static IServiceCollection AddInfraestruturaComum(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddHealthChecks();

        services.AddHttpContextAccessor();
        services.AddTransient<AuthForwardHandler>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // A configuração é lida de forma "preguiçosa" (na primeira requisição),
        // o que permite trocar valores em testes e por variáveis de ambiente.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, config) =>
            {
                var chave = config["Jwt:Key"];
                if (string.IsNullOrWhiteSpace(chave) || chave.Length < 32)
                    throw new InvalidOperationException(
                        "Configure 'Jwt:Key' com pelo menos 32 caracteres (user-secrets ou variável Jwt__Key).");

                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = config["Jwt:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = config["Jwt:Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });

        services.AddAuthorization();
        return services;
    }
}
