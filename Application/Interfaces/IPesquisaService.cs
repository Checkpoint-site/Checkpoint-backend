using Application.Dtos.Pesquisa.Requests;
using Application.Dtos.Pesquisa.Responses;

namespace Application.Interfaces;

public interface IPesquisaService
{
    Task<PesquisaResponseDto> PesquisarAsync(
        PesquisarRequestDto request,
        CancellationToken cancellationToken = default
    );
}
