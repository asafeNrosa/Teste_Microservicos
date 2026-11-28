using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ocelot.json tem as rotas para rodar localmente; ocelot.Docker.json troca os hosts no Docker.
builder.Configuration
    .AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

var origens = builder.Configuration.GetSection("Cors:Origens").Get<string[]>() ?? ["http://localhost:4200"];
builder.Services.AddCors(options => options.AddPolicy("Front", policy => policy
    .WithOrigins(origens)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Content-Disposition")));

builder.Services.AddHealthChecks();
builder.Services.AddOcelot(builder.Configuration);

var app = builder.Build();

app.UseCors("Front");

// Os endpoints próprios do Gateway (login e health) rodam ANTES do Ocelot.
// Sem UseRouting/UseEndpoints explícitos aqui, o Ocelot responderia 404 para eles.
app.UseRouting();
app.UseEndpoints(endpoints =>
{
    endpoints.MapPost("/auth/login", Login);
    endpoints.MapHealthChecks("/health");
});

await app.UseOcelot();

app.Run();

static IResult Login(LoginRequest request, IConfiguration config)
{
    var usuario = config["Auth:Username"];
    var senha = config["Auth:Password"];
    var chave = config["Jwt:Key"];

    if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(senha) || string.IsNullOrEmpty(chave) || chave.Length < 32)
        return Results.Problem(statusCode: 500, title: "Autenticação não configurada no Gateway (Auth e Jwt).");

    if (!Igual(request.Username, usuario) || !Igual(request.Password, senha))
        return Results.Problem(statusCode: 401, title: "Usuário ou senha inválidos.");

    var expiraEm = DateTime.UtcNow.AddMinutes(config.GetValue("Jwt:ExpiracaoMinutos", 60));
    var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = config["Jwt:Issuer"],
        Audience = config["Jwt:Audience"],
        Expires = expiraEm,
        Claims = new Dictionary<string, object>
        {
            ["sub"] = usuario,
            ["name"] = usuario,
            ["role"] = "Admin"
        },
        SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)), SecurityAlgorithms.HmacSha256)
    });

    return Results.Ok(new LoginResponse(token, expiraEm, usuario));
}

// Comparação em tempo constante: não revela pelo tempo de resposta quantos caracteres acertaram.
static bool Igual(string? informado, string esperado)
    => informado is not null
       && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(informado), Encoding.UTF8.GetBytes(esperado));

public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, DateTime ExpiraEm, string Usuario);

public partial class Program { }
