using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProdutosApi.Data;
using ProdutosApi.DTOs;
using ProdutosApi.Models;

namespace ProdutosApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProdutosController(ProdutosContext context, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProdutoDto>>> GetAll()
    {
        var produtos = await context.Produtos.AsNoTracking().OrderBy(p => p.Codigo).ToListAsync();
        return mapper.Map<List<ProdutoDto>>(produtos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProdutoDto>> GetById(int id)
    {
        var produto = await context.Produtos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (produto is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Produto não encontrado.");

        return mapper.Map<ProdutoDto>(produto);
    }

    [HttpPost]
    public async Task<ActionResult<ProdutoDto>> Create(ProdutoInputDto dto)
    {
        dto.Codigo = dto.Codigo.Trim();
        if (await context.Produtos.AnyAsync(p => p.Codigo == dto.Codigo))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Já existe um produto com este código.");

        var produto = mapper.Map<Produto>(dto);
        context.Produtos.Add(produto);
        await context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = produto.Id }, mapper.Map<ProdutoDto>(produto));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProdutoDto>> Update(int id, ProdutoInputDto dto)
    {
        var produto = await context.Produtos.FirstOrDefaultAsync(p => p.Id == id);
        if (produto is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Produto não encontrado.");

        dto.Codigo = dto.Codigo.Trim();
        if (await context.Produtos.AnyAsync(p => p.Codigo == dto.Codigo && p.Id != id))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Já existe um produto com este código.");

        mapper.Map(dto, produto);
        await context.SaveChangesAsync();

        return mapper.Map<ProdutoDto>(produto);
    }

    /// <summary>Exclusão lógica: o produto fica inativo e some das listagens.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var produto = await context.Produtos.FirstOrDefaultAsync(p => p.Id == id);
        if (produto is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Produto não encontrado.");

        produto.Ativo = false;
        await context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Baixa atômica: confere e subtrai em um único UPDATE no banco,
    /// então duas requisições simultâneas nunca vendem o mesmo saldo.
    /// </summary>
    [HttpPut("{id:int}/baixar-saldo")]
    public async Task<ActionResult<SaldoDto>> BaixarSaldo(int id, MovimentoSaldoDto dto)
    {
        var quantidade = dto.Quantidade;
        var linhas = await context.Produtos
            .Where(p => p.Id == id && p.Saldo >= quantidade)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Saldo, p => p.Saldo - quantidade));

        if (linhas == 0)
        {
            var existe = await context.Produtos.AnyAsync(p => p.Id == id);
            return existe
                ? Problem(statusCode: StatusCodes.Status409Conflict, title: "Saldo insuficiente.")
                : Problem(statusCode: StatusCodes.Status404NotFound, title: "Produto não encontrado.");
        }

        return await SaldoAtual(id);
    }

    /// <summary>Devolve saldo. Usado como compensação quando o fechamento de uma nota falha no meio.</summary>
    [HttpPut("{id:int}/repor-saldo")]
    public async Task<ActionResult<SaldoDto>> ReporSaldo(int id, MovimentoSaldoDto dto)
    {
        var quantidade = dto.Quantidade;
        var linhas = await context.Produtos
            .IgnoreQueryFilters()
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Saldo, p => p.Saldo + quantidade));

        if (linhas == 0)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Produto não encontrado.");

        return await SaldoAtual(id);
    }

    private async Task<SaldoDto> SaldoAtual(int id)
    {
        var saldo = await context.Produtos.IgnoreQueryFilters()
            .Where(p => p.Id == id)
            .Select(p => p.Saldo)
            .FirstAsync();
        return new SaldoDto(id, saldo);
    }
}
