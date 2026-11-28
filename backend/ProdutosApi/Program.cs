using Microsoft.EntityFrameworkCore;
using ProdutosApi.Data;
using Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ProdutosContext>((sp, options) =>
    options.UseSqlServer(
        sp.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()));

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

await app.MigrarBancoAsync<ProdutosContext>();

app.Run();

// Permite que os testes de integração criem a API em memória (WebApplicationFactory<Program>).
public partial class Program { }
