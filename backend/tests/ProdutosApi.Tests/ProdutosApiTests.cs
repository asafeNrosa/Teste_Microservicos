using System.Net;
using System.Net.Http.Json;
using ProdutosApi.DTOs;
using ProdutosApi.Mappings;
using ProdutosApi.Models;
using Testes.Comum;

namespace ProdutosApi.Tests;

public class MapeamentoTests
{
    [Fact]
    public void Atualizar_nao_altera_campos_do_servidor()
    {
        var criadoEm = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var produto = new Produto { Id = 7, Codigo = "A", Descricao = "B", Saldo = 1, DataCriacao = criadoEm };

        new ProdutoInputDto { Codigo = "X", Descricao = "Y", Saldo = 9 }.AplicarEm(produto);

        Assert.Equal(7, produto.Id);
        Assert.Equal(criadoEm, produto.DataCriacao);
        Assert.True(produto.Ativo);
        Assert.Equal(("X", "Y", 9), (produto.Codigo, produto.Descricao, produto.Saldo));
    }
}

[Collection(SqlServerCollection.Nome)]
public class ProdutosApiTests(SqlServerFixture sql) : IAsyncLifetime
{
    private ApiFactory<Program> _api = null!;
    private HttpClient _cliente = null!;

    public Task InitializeAsync()
    {
        _api = new ApiFactory<Program>(sql.NovoBanco("Produtos"));
        _cliente = _api.ClienteAutenticado();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    private async Task<ProdutoDto> Criar(string codigo, int saldo)
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/produtos", new { codigo, descricao = $"Produto {codigo}", saldo });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<ProdutoDto>())!;
    }

    [Fact]
    public async Task Sem_token_retorna_401()
    {
        var resposta = await _api.CreateClient().GetAsync("/api/produtos");
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Criar_ignora_id_e_data_enviados_pelo_cliente()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/produtos",
            new { id = 999, codigo = "P-1", descricao = "Parafuso", saldo = 10, dataCriacao = "2000-01-01" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var produto = (await resposta.Content.ReadFromJsonAsync<ProdutoDto>())!;
        Assert.NotEqual(999, produto.Id);
        Assert.True(produto.DataCriacao > DateTime.UtcNow.AddMinutes(-5), "DataCriacao deveria ser a data atual.");
    }

    [Theory]
    [InlineData("", "Descrição", 1)]
    [InlineData("P-1", "", 1)]
    [InlineData("P-1", "Descrição", -1)]
    public async Task Validacao_recusa_dados_invalidos(string codigo, string descricao, int saldo)
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/produtos", new { codigo, descricao, saldo });
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Codigo_duplicado_retorna_409()
    {
        await Criar("P-1", 1);
        var resposta = await _cliente.PostAsJsonAsync("/api/produtos", new { codigo = "P-1", descricao = "Outro", saldo = 1 });
        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Baixas_simultaneas_nao_vendem_mais_que_o_saldo()
    {
        var produto = await Criar("P-1", 3);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            _cliente.PutAsJsonAsync($"/api/produtos/{produto.Id}/baixar-saldo", new { quantidade = 1 })));

        Assert.Equal(3, respostas.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(2, respostas.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var atual = await _cliente.GetFromJsonAsync<ProdutoDto>($"/api/produtos/{produto.Id}");
        Assert.Equal(0, atual!.Saldo);
    }

    [Fact]
    public async Task Baixa_com_quantidade_zero_retorna_400()
    {
        var produto = await Criar("P-1", 3);
        var resposta = await _cliente.PutAsJsonAsync($"/api/produtos/{produto.Id}/baixar-saldo", new { quantidade = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Repor_saldo_devolve_quantidade()
    {
        var produto = await Criar("P-1", 3);
        await _cliente.PutAsJsonAsync($"/api/produtos/{produto.Id}/baixar-saldo", new { quantidade = 2 });
        var resposta = await _cliente.PutAsJsonAsync($"/api/produtos/{produto.Id}/repor-saldo", new { quantidade = 2 });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var saldo = await resposta.Content.ReadFromJsonAsync<SaldoDto>();
        Assert.Equal(3, saldo!.Saldo);
    }

    [Fact]
    public async Task Excluir_e_logico_e_libera_o_codigo()
    {
        var produto = await Criar("P-1", 3);

        var exclusao = await _cliente.DeleteAsync($"/api/produtos/{produto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, exclusao.StatusCode);

        var busca = await _cliente.GetAsync($"/api/produtos/{produto.Id}");
        Assert.Equal(HttpStatusCode.NotFound, busca.StatusCode);

        var lista = await _cliente.GetFromJsonAsync<List<ProdutoDto>>("/api/produtos");
        Assert.DoesNotContain(lista!, p => p.Id == produto.Id);

        // O índice único é filtrado por Ativo = 1: o código pode ser cadastrado de novo.
        await Criar("P-1", 5);
    }

    [Fact]
    public async Task Excluir_exige_perfil_admin()
    {
        var produto = await Criar("P-1", 3);
        var resposta = await _api.ClienteAutenticado("Operador").DeleteAsync($"/api/produtos/{produto.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }
}
