using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NotasApi.DTOs;
using NotasApi.Mappings;
using NotasApi.Models;
using NotasApi.Services;
using Testes.Comum;

namespace NotasApi.Tests;

public class MapeamentoTests
{
    [Fact]
    public void Item_mapeado_preserva_o_ProdutoId()
    {
        // O bug original: o ProdutoId do item saía como 0 e o estoque nunca baixava.
        var dto = new ItemNota { Id = 1, ProdutoId = 42, ProdutoCodigo = "P", ProdutoDescricao = "D", Quantidade = 3 }.ParaDto();
        Assert.Equal(42, dto.ProdutoId);
    }
}

[Collection(SqlServerCollection.Nome)]
public class NotasApiTests(SqlServerFixture sql) : IAsyncLifetime
{
    private readonly ProdutosFalso _produtos = new();
    private ApiFactory<Program> _api = null!;
    private HttpClient _cliente = null!;

    public Task InitializeAsync()
    {
        _api = new ApiFactory<Program>(sql.NovoBanco("Notas"), services =>
        {
            services.RemoveAll<IProdutosService>();
            services.AddSingleton<IProdutosService>(_produtos);
        });
        _cliente = _api.ClienteAutenticado();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    private async Task<NotaDto> Ler(HttpResponseMessage resposta)
        => (await resposta.Content.ReadFromJsonAsync<NotaDto>(ApiFactory<Program>.Json))!;

    private async Task<NotaDto> CriarNota()
    {
        var resposta = await _cliente.PostAsync("/api/notas", null);
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return await Ler(resposta);
    }

    private Task<HttpResponseMessage> Adicionar(int notaId, int produtoId, int quantidade)
        => _cliente.PutAsJsonAsync($"/api/notas/{notaId}/adicionar-item", new { produtoId, quantidade });

    [Fact]
    public async Task Sem_token_retorna_401()
    {
        var resposta = await _api.CreateClient().GetAsync("/api/notas");
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Numeros_de_nota_sao_unicos_mesmo_em_paralelo()
    {
        var respostas = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => _cliente.PostAsync("/api/notas", null)));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var numeros = await Task.WhenAll(respostas.Select(async r => (await Ler(r)).NumSequencial));
        Assert.Equal(10, numeros.Distinct().Count());
    }

    [Fact]
    public async Task Adicionar_o_mesmo_produto_soma_e_guarda_snapshot()
    {
        _produtos.Cadastrar(1, "P-1", 10);
        var nota = await CriarNota();

        await Adicionar(nota.Id, 1, 3);
        var resposta = await Adicionar(nota.Id, 1, 2);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var atual = await Ler(resposta);
        var item = Assert.Single(atual.Itens);
        Assert.Equal(1, item.ProdutoId);
        Assert.Equal(5, item.Quantidade);
        Assert.Equal("Produto P-1", item.ProdutoDescricao);
    }

    [Fact]
    public async Task Adicionar_acima_do_saldo_considera_o_total_da_nota()
    {
        _produtos.Cadastrar(1, "P-1", 5);
        var nota = await CriarNota();

        Assert.Equal(HttpStatusCode.OK, (await Adicionar(nota.Id, 1, 3)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Adicionar(nota.Id, 1, 3)).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task Quantidade_invalida_retorna_400(int quantidade)
    {
        _produtos.Cadastrar(1, "P-1", 5);
        var nota = await CriarNota();
        Assert.Equal(HttpStatusCode.BadRequest, (await Adicionar(nota.Id, 1, quantidade)).StatusCode);
    }

    [Fact]
    public async Task Fechar_baixa_o_estoque_uma_unica_vez()
    {
        _produtos.Cadastrar(1, "P-1", 10);
        var nota = await CriarNota();
        await Adicionar(nota.Id, 1, 3);

        var fechamento = await _cliente.PostAsync($"/api/notas/{nota.Id}/fechar", null);
        Assert.Equal(HttpStatusCode.OK, fechamento.StatusCode);
        var fechada = await Ler(fechamento);
        Assert.Equal(StatusNota.Fechada, fechada.Status);
        Assert.NotNull(fechada.DataFechamento);
        Assert.Equal(7, _produtos.Saldo(1));

        var deNovo = await _cliente.PostAsync($"/api/notas/{nota.Id}/fechar", null);
        Assert.Equal(HttpStatusCode.Conflict, deNovo.StatusCode);
        Assert.Equal(7, _produtos.Saldo(1));

        Assert.Equal(HttpStatusCode.Conflict, (await Adicionar(nota.Id, 1, 1)).StatusCode);
    }

    [Fact]
    public async Task Fechamentos_simultaneos_baixam_uma_vez_so()
    {
        _produtos.Cadastrar(1, "P-1", 10);
        var nota = await CriarNota();
        await Adicionar(nota.Id, 1, 3);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => _cliente.PostAsync($"/api/notas/{nota.Id}/fechar", null)));

        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, _produtos.Saldo(1));
    }

    [Fact]
    public async Task Fechar_com_falha_devolve_o_que_ja_foi_baixado()
    {
        _produtos.Cadastrar(1, "P-1", 10);
        _produtos.Cadastrar(2, "P-2", 5);
        var nota = await CriarNota();
        await Adicionar(nota.Id, 1, 4);
        await Adicionar(nota.Id, 2, 5);

        // Outra venda consumiu o saldo do P-2 depois que ele entrou na nota.
        _produtos.DefinirSaldo(2, 1);

        var fechamento = await _cliente.PostAsync($"/api/notas/{nota.Id}/fechar", null);

        Assert.Equal(HttpStatusCode.Conflict, fechamento.StatusCode);
        Assert.Equal(10, _produtos.Saldo(1)); // compensado
        Assert.Equal(1, _produtos.Saldo(2));

        var atual = await _cliente.GetFromJsonAsync<NotaDto>($"/api/notas/{nota.Id}", ApiFactory<Program>.Json);
        Assert.Equal(StatusNota.Aberta, atual!.Status);
        Assert.Null(atual.DataFechamento);
    }

    [Fact]
    public async Task Fechar_nota_vazia_retorna_409()
    {
        var nota = await CriarNota();
        var resposta = await _cliente.PostAsync($"/api/notas/{nota.Id}/fechar", null);
        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Remover_item_de_nota_aberta()
    {
        _produtos.Cadastrar(1, "P-1", 10);
        var nota = await CriarNota();
        var comItem = await Ler(await Adicionar(nota.Id, 1, 2));

        var resposta = await _cliente.DeleteAsync($"/api/notas/{nota.Id}/itens/{comItem.Itens[0].Id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Empty((await Ler(resposta)).Itens);
    }
}
