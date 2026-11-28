using NotasApi.DTOs;
using NotasApi.Services;

namespace NotasApi.Tests;

/// <summary>
/// Substitui a ProdutosApi nos testes: guarda os saldos em memória.
/// Só é possível porque o controller depende de IProdutosService, e não da classe HTTP.
/// </summary>
public class ProdutosFalso : IProdutosService
{
    private readonly object _trava = new();
    private readonly Dictionary<int, ProdutoExternoDto> _produtos = new();

    public void Cadastrar(int id, string codigo, int saldo)
    {
        lock (_trava)
            _produtos[id] = new ProdutoExternoDto { Id = id, Codigo = codigo, Descricao = $"Produto {codigo}", Saldo = saldo };
    }

    public int Saldo(int id)
    {
        lock (_trava) return _produtos[id].Saldo;
    }

    public void DefinirSaldo(int id, int saldo)
    {
        lock (_trava) _produtos[id].Saldo = saldo;
    }

    public Task<ProdutoExternoDto?> ObterAsync(int produtoId, CancellationToken ct = default)
    {
        lock (_trava)
        {
            if (!_produtos.TryGetValue(produtoId, out var p))
                return Task.FromResult<ProdutoExternoDto?>(null);
            return Task.FromResult<ProdutoExternoDto?>(new ProdutoExternoDto { Id = p.Id, Codigo = p.Codigo, Descricao = p.Descricao, Saldo = p.Saldo });
        }
    }

    public Task<ResultadoMovimento> BaixarSaldoAsync(int produtoId, int quantidade, CancellationToken ct = default)
    {
        lock (_trava)
        {
            if (!_produtos.TryGetValue(produtoId, out var p))
                return Task.FromResult(ResultadoMovimento.NaoEncontrado);
            if (p.Saldo < quantidade)
                return Task.FromResult(ResultadoMovimento.SaldoInsuficiente);
            p.Saldo -= quantidade;
            return Task.FromResult(ResultadoMovimento.Sucesso);
        }
    }

    public Task<ResultadoMovimento> ReporSaldoAsync(int produtoId, int quantidade, CancellationToken ct = default)
    {
        lock (_trava)
        {
            if (!_produtos.TryGetValue(produtoId, out var p))
                return Task.FromResult(ResultadoMovimento.NaoEncontrado);
            p.Saldo += quantidade;
            return Task.FromResult(ResultadoMovimento.Sucesso);
        }
    }
}
