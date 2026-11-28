using ImpressaoApi.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using Shared;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ImpressaoContext>((sp, options) =>
    options.UseSqlServer(
        sp.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()));

builder.Services
    .AddHttpClient("NotasApi", (sp, client) =>
    {
        var url = sp.GetRequiredService<IConfiguration>()["ServiceUrls:NotasApi"]
                  ?? throw new InvalidOperationException("Configure 'ServiceUrls:NotasApi'.");
        client.BaseAddress = new Uri(url);
        client.Timeout = TimeSpan.FromSeconds(10);
    })
    .AddHttpMessageHandler<AuthForwardHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter()));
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

await app.MigrarBancoAsync<ImpressaoContext>();

app.Run();

public partial class Program { }
