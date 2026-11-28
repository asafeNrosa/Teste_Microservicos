using System.Net;
using AutoMapper;
using ImpressaoApi.Data;
using ImpressaoApi.DTOs;
using ImpressaoApi.Models;
using ImpressaoApi.Pdf;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImpressaoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ImpressaoController(
    ImpressaoContext context,
    IMapper mapper,
    IHttpClientFactory httpClientFactory) : ControllerBase
{
    /// <summary>Histórico de impressões (auditoria). Somente leitura.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ImpressaoLogDto>>> GetAll()
    {
        var logs = await context.ImpressaoLogs.AsNoTracking().OrderByDescending(l => l.DataImpressao).ToListAsync();
        return mapper.Map<List<ImpressaoLogDto>>(logs);
    }

    /// <summary>
    /// Gera o PDF de uma nota fechada. Não altera a nota nem o estoque:
    /// pode ser chamado quantas vezes for preciso (reimpressão).
    /// </summary>
    [HttpGet("{notaId:int}/pdf")]
    public async Task<IActionResult> GerarPdf(int notaId, CancellationToken ct)
    {
        var notas = httpClientFactory.CreateClient("NotasApi");
        using var resposta = await notas.GetAsync($"/api/notas/{notaId}", ct);

        if (resposta.StatusCode == HttpStatusCode.NotFound)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Nota não encontrada.");

        resposta.EnsureSuccessStatusCode();
        var nota = await resposta.Content.ReadFromJsonAsync<NotaDto>(ct);
        if (nota is null)
            return Problem(statusCode: StatusCodes.Status502BadGateway, title: "Resposta inválida do serviço de notas.");

        if (nota.Status != "Fechada")
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Feche a nota antes de imprimir.");

        var agora = DateTime.UtcNow;
        var pdf = NotaPdf.Gerar(nota, agora);

        context.ImpressaoLogs.Add(new ImpressaoLog { NotaId = nota.Id, DataImpressao = agora, Status = "Sucesso" });
        await context.SaveChangesAsync(ct);

        return File(pdf, "application/pdf", $"Nota_{nota.NumSequencial}.pdf");
    }
}
