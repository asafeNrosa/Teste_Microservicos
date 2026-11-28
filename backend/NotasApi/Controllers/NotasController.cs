using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotasApi.Data;
using NotasApi.DTOs;
using NotasApi.Models;
using NotasApi.Services;

namespace NotasApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotasController(
    NotasContext context,
    IMapper mapper,
    IProdutosService produtos,
    ILogger<NotasController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<NotaDto>>> GetAll()
    {
        var notas = await context.NotasFiscais
            .AsNoTracking()
            .Include(n => n.Itens)
            .OrderByDescending(n => n.NumSequencial)
            .ToListAsync();

        return mapper.Map<List<NotaDto>>(notas);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<NotaDto>> GetById(int id)
    {
        var nota = await CarregarNota(id, rastrear: false);
        if (nota is null)
            return NotaNaoEncontrada();

        return mapper.Map<NotaDto>(nota);
    }

    /// <summary>Cria uma nota vazia. O número vem da SEQUENCE do banco, nunca do cliente.</summary>
    [HttpPost]
    public async Task<ActionResult<NotaDto>> Create()
    {
        var nota = new NotaFiscal();
        context.NotasFiscais.Add(nota);
        await context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = nota.Id }, mapper.Map<NotaDto>(nota));
    }

    /// <summary>
    /// Inclui um produto na nota. Se o produto já estiver na nota, soma a quantidade.
    /// O saldo é conferido contra o total do item, mas a baixa real só acontece no fechamento.
    /// </summary>
    [HttpPut("{id:int}/adicionar-item")]
    public async Task<ActionResult<NotaDto>> AdicionarItem(int id, AdicionarItemDto dto, CancellationToken ct)
    {
        var nota = await CarregarNota(id, rastrear: true);
        if (nota is null)
            return NotaNaoEncontrada();

        if (nota.Status != StatusNota.Aberta)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Só é possível alterar notas abertas.");

        var produto = await produtos.ObterAsync(dto.ProdutoId, ct);
        if (produto is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Produto não encontrado.");

        var item = nota.Itens.FirstOrDefault(i => i.ProdutoId == dto.ProdutoId);
        var total = (item?.Quantidade ?? 0) + dto.Quantidade;

        if (produto.Saldo < total)
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"Saldo insuficiente para {produto.Codigo}. Disponível: {produto.Saldo}, na nota: {total}.");

        if (item is null)
        {
            nota.Itens.Add(new ItemNota
            {
                ProdutoId = produto.Id,
                ProdutoCodigo = produto.Codigo,
                ProdutoDescricao = produto.Descricao,
                Quantidade = dto.Quantidade
            });
        }
        else
        {
            item.Quantidade = total;
            item.ProdutoCodigo = produto.Codigo;
            item.ProdutoDescricao = produto.Descricao;
        }

        await context.SaveChangesAsync(ct);
        return mapper.Map<NotaDto>(nota);
    }

    [HttpDelete("{id:int}/itens/{itemId:int}")]
    public async Task<ActionResult<NotaDto>> RemoverItem(int id, int itemId)
    {
        var nota = await CarregarNota(id, rastrear: true);
        if (nota is null)
            return NotaNaoEncontrada();

        if (nota.Status != StatusNota.Aberta)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Só é possível alterar notas abertas.");

        var item = nota.Itens.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Item não encontrado nesta nota.");

        nota.Itens.Remove(item);
        await context.SaveChangesAsync();
        return mapper.Map<NotaDto>(nota);
    }

    /// <summary>
    /// Fecha a nota e baixa o estoque de cada item na ProdutosApi.
    /// 1. Marca a nota como Fechada com um UPDATE condicional (só se ainda estiver Aberta e tiver itens),
    ///    o que impede dois fechamentos simultâneos da mesma nota.
    /// 2. Baixa o saldo item a item.
    /// 3. Se alguma baixa falhar, devolve o que já foi baixado (compensação) e reabre a nota.
    /// </summary>
    [HttpPost("{id:int}/fechar")]
    public async Task<ActionResult<NotaDto>> Fechar(int id, CancellationToken ct)
    {
        var fechadaEm = DateTime.UtcNow;
        var reservada = await context.NotasFiscais
            .Where(n => n.Id == id && n.Status == StatusNota.Aberta && n.Itens.Any())
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.Status, StatusNota.Fechada)
                .SetProperty(n => n.DataFechamento, fechadaEm), ct);

        if (reservada == 0)
        {
            var atual = await CarregarNota(id, rastrear: false);
            if (atual is null)
                return NotaNaoEncontrada();
            if (atual.Status == StatusNota.Fechada)
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Esta nota já está fechada.");
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Inclua ao menos um item antes de fechar a nota.");
        }

        var itens = await context.NotasProdutos.AsNoTracking().Where(i => i.NotaId == id).ToListAsync(ct);
        var baixados = new List<ItemNota>();

        foreach (var item in itens)
        {
            var resultado = await produtos.BaixarSaldoAsync(item.ProdutoId, item.Quantidade, ct);
            if (resultado == ResultadoMovimento.Sucesso)
            {
                baixados.Add(item);
                continue;
            }

            await Compensar(id, baixados);

            return resultado switch
            {
                ResultadoMovimento.SaldoInsuficiente => Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: $"Saldo insuficiente para {item.ProdutoCodigo}. A nota continua aberta."),
                ResultadoMovimento.NaoEncontrado => Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: $"O produto {item.ProdutoCodigo} não está mais disponível. Remova-o da nota."),
                _ => Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Não foi possível falar com o serviço de produtos. A nota continua aberta.")
            };
        }

        var fechada = await CarregarNota(id, rastrear: false);
        return mapper.Map<NotaDto>(fechada!);
    }

    private async Task Compensar(int notaId, List<ItemNota> baixados)
    {
        // CancellationToken.None: a compensação precisa terminar mesmo se o cliente desistir da requisição.
        foreach (var item in baixados)
        {
            var resultado = await produtos.ReporSaldoAsync(item.ProdutoId, item.Quantidade, CancellationToken.None);
            if (resultado != ResultadoMovimento.Sucesso)
                logger.LogCritical(
                    "INCONSISTÊNCIA: não foi possível devolver {Quantidade} un. do produto {ProdutoId} (nota {NotaId}).",
                    item.Quantidade, item.ProdutoId, notaId);
        }

        await context.NotasFiscais
            .Where(n => n.Id == notaId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.Status, StatusNota.Aberta)
                .SetProperty(n => n.DataFechamento, (DateTime?)null), CancellationToken.None);
    }

    private Task<NotaFiscal?> CarregarNota(int id, bool rastrear)
    {
        var consulta = context.NotasFiscais.Include(n => n.Itens).AsQueryable();
        if (!rastrear)
            consulta = consulta.AsNoTracking();
        return consulta.FirstOrDefaultAsync(n => n.Id == id);
    }

    private ObjectResult NotaNaoEncontrada()
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "Nota não encontrada.");
}
