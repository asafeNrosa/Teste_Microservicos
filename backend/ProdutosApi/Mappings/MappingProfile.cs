using AutoMapper;
using ProdutosApi.DTOs;
using ProdutosApi.Models;

namespace ProdutosApi.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Produto, ProdutoDto>();

        CreateMap<ProdutoInputDto, Produto>()
            .ForMember(p => p.Id, o => o.Ignore())
            .ForMember(p => p.Ativo, o => o.Ignore())
            .ForMember(p => p.DataCriacao, o => o.Ignore());
    }
}
