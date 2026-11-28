using ImpressaoApi.DTOs;
using ImpressaoApi.Models;

namespace ImpressaoApi.Mappings;

public static class ImpressaoMapeamento
{
    public static ImpressaoLogDto ParaDto(this ImpressaoLog log) => new()
    {
        Id = log.Id,
        NotaId = log.NotaId,
        DataImpressao = log.DataImpressao,
        Status = log.Status,
        MensagemErro = log.MensagemErro
    };
}
