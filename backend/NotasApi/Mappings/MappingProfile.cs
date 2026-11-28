using AutoMapper;
using NotasApi.DTOs;
using NotasApi.Models;

namespace NotasApi.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<NotaFiscal, NotaDto>();
        CreateMap<ItemNota, ItemNotaDto>();
    }
}
