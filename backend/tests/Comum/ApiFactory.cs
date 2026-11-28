using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Testes.Comum;

public static class TokenTeste
{
    public const string Chave = "chave-de-teste-com-pelo-menos-32-caracteres!";
    public const string Emissor = "korp-gateway";
    public const string Audiencia = "korp-apis";

    public static string Gerar(string perfil = "Admin")
        => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emissor,
            Audience = Audiencia,
            Expires = DateTime.UtcNow.AddMinutes(10),
            Claims = new Dictionary<string, object> { ["sub"] = "teste", ["name"] = "teste", ["role"] = perfil },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Chave)), SecurityAlgorithms.HmacSha256)
        });
}

/// <summary>Sobe a API em memória apontando para um banco de teste e com a chave JWT de teste.</summary>
public class ApiFactory<TProgram>(string conexao, Action<IServiceCollection>? servicos = null)
    : WebApplicationFactory<TProgram> where TProgram : class
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = conexao,
            ["Jwt:Key"] = TokenTeste.Chave,
            ["Jwt:Issuer"] = TokenTeste.Emissor,
            ["Jwt:Audience"] = TokenTeste.Audiencia,
            ["ServiceUrls:ProdutosApi"] = "http://produtos-api.teste",
            ["ServiceUrls:NotasApi"] = "http://notas-api.teste"
        }));

        if (servicos is not null)
            builder.ConfigureTestServices(servicos);
    }

    public HttpClient ClienteAutenticado(string perfil = "Admin")
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenTeste.Gerar(perfil));
        return cliente;
    }
}
