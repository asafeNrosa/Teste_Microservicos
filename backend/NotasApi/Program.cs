using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NotasApi.Data;
using NotasApi.Services;
using Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<NotasContext>((sp, options) =>
    options.UseSqlServer(
        sp.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()));

builder.Services
    .AddHttpClient<IProdutosService, ProdutosService>((sp, client) =>
    {
        var url = sp.GetRequiredService<IConfiguration>()["ServiceUrls:ProdutosApi"]
                  ?? throw new InvalidOperationException("Configure 'ServiceUrls:ProdutosApi'.");
        client.BaseAddress = new Uri(url);
        client.Timeout = TimeSpan.FromSeconds(10);
    })
    .AddHttpMessageHandler<AuthForwardHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddInfraestruturaComum();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

await app.MigrarBancoAsync<NotasContext>();

app.Run();

public partial class Program { }
