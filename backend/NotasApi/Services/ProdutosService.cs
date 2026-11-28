using System.Net;
using NotasApi.DTOs;

namespace NotasApi.Services;

public enum ResultadoMovimento
{
    Sucesso,
    NaoEncontrado,
    SaldoInsuficiente,
    Falha
}

/// <summary>
/// Contrato com a ProdutosApi. O controller depende desta interface, e não da
/// classe concreta, para que os testes possam trocar a chamada HTTP por um falso.
/// </summary>
public interface IProdutosService
{
    Task<ProdutoExternoDto?> ObterAsync(int produtoId, CancellationToken ct = default);
    Task<ResultadoMovimento> BaixarSaldoAsync(int produtoId, int quantidade, CancellationToken ct = default);
    Task<ResultadoMovimento> ReporSaldoAsync(int produtoId, int quantidade, CancellationToken ct = default);
}

public class ProdutosService(HttpClient http, ILogger<ProdutosService> logger) : IProdutosService
{
    public async Task<ProdutoExternoDto?> ObterAsync(int produtoId, CancellationToken ct = default)
    {
        using var resposta = await http.GetAsync($"/api/produtos/{produtoId}", ct);
        if (resposta.StatusCode == HttpStatusCode.NotFound)
            return null;

        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadFromJsonAsync<ProdutoExternoDto>(ct);
    }

    public Task<ResultadoMovimento> BaixarSaldoAsync(int produtoId, int quantidade, CancellationToken ct = default)
        => MovimentarAsync($"/api/produtos/{produtoId}/baixar-saldo", quantidade, ct);

    public Task<ResultadoMovimento> ReporSaldoAsync(int produtoId, int quantidade, CancellationToken ct = default)
        => MovimentarAsync($"/api/produtos/{produtoId}/repor-saldo", quantidade, ct);

    private async Task<ResultadoMovimento> MovimentarAsync(string url, int quantidade, CancellationToken ct)
    {
        try
        {
            using var resposta = await http.PutAsJsonAsync(url, new { quantidade }, ct);
            return resposta.StatusCode switch
            {
                HttpStatusCode.OK => ResultadoMovimento.Sucesso,
                HttpStatusCode.NotFound => ResultadoMovimento.NaoEncontrado,
                HttpStatusCode.Conflict => ResultadoMovimento.SaldoInsuficiente,
                _ => ResultadoMovimento.Falha
            };
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Falha ao chamar {Url}", url);
            return ResultadoMovimento.Falha;
        }
    }
}
