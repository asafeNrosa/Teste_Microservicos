using System.Net;
using System.Net.Http.Json;
using System.Text;
using AutoMapper;
using ImpressaoApi.DTOs;
using ImpressaoApi.Mappings;
using ImpressaoApi.Pdf;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;
using Testes.Comum;

namespace ImpressaoApi.Tests;

public class MapeamentoEPdfTests
{
    [Fact]
    public void Configuracao_do_AutoMapper_e_valida()
    {
        new MapperConfiguration(c => c.AddProfile<MappingProfile>()).AssertConfigurationIsValid();
    }

    [Fact]
    public void Gera_um_pdf_valido()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var pdf = NotaPdf.Gerar(NotasFalsas.Nota(1, "Fechada"), DateTime.UtcNow);

        Assert.True(pdf.Length > 500);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }
}

/// <summary>Responde como a NotasApi responderia, sem subir a NotasApi.</summary>
public class NotasFalsas : HttpMessageHandler
{
    public static NotaDto Nota(int id, string status) => new()
    {
        Id = id,
        NumSequencial = 100 + id,
        Status = status,
        DataCriacao = DateTime.UtcNow,
        DataFechamento = status == "Fechada" ? DateTime.UtcNow : null,
        Itens = [new ItemNotaDto { ProdutoId = 1, ProdutoCodigo = "P-1", ProdutoDescricao = "Parafuso", Quantidade = 3 }]
    };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var resposta = request.RequestUri!.AbsolutePath switch
        {
            "/api/notas/1" => new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Nota(1, "Fechada")) },
            "/api/notas/2" => new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Nota(2, "Aberta")) },
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        };
        return Task.FromResult(resposta);
    }
}

[Collection(SqlServerCollection.Nome)]
public class ImpressaoApiTests(SqlServerFixture sql) : IAsyncLifetime
{
    private ApiFactory<Program> _api = null!;
    private HttpClient _cliente = null!;

    public Task InitializeAsync()
    {
        _api = new ApiFactory<Program>(sql.NovoBanco("Impressao"), services =>
            services.AddHttpClient("NotasApi").ConfigurePrimaryHttpMessageHandler(() => new NotasFalsas()));
        _cliente = _api.ClienteAutenticado();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task Imprime_nota_fechada_e_registra_log_a_cada_impressao()
    {
        for (var i = 0; i < 2; i++)
        {
            var resposta = await _cliente.GetAsync("/api/impressao/1/pdf");
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
            Assert.Equal("application/pdf", resposta.Content.Headers.ContentType!.MediaType);
        }

        var logs = await _cliente.GetFromJsonAsync<List<ImpressaoLogDto>>("/api/impressao");
        Assert.Equal(2, logs!.Count(l => l.NotaId == 1));
    }

    [Fact]
    public async Task Nota_aberta_retorna_409()
    {
        var resposta = await _cliente.GetAsync("/api/impressao/2/pdf");
        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Nota_inexistente_retorna_404()
    {
        var resposta = await _cliente.GetAsync("/api/impressao/99/pdf");
        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
