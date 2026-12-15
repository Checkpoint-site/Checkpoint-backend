using Application.Dtos.Denuncias.Requests;
using Application.Dtos.Denuncias.Responses;

namespace Application.Interfaces;

public interface IDenunciaService
{
    Task<DenunciaResponseDto> CriarAsync(
        int idUsuarioDenunciante,
        CriarDenunciaRequestDto request,
        CancellationToken cancellationToken = default
    );

    Task<ListaDenunciasResponseDto> ListarAsync(
        int idModerador,
        string? status = null,
        string? tipoAlvo = null,
        int limite = 50,
        CancellationToken cancellationToken = default
    );

    Task<DenunciaResponseDto> ResolverAsync(
        int idDenuncia,
        int idAvaliador,
        ResolverDenunciaRequestDto request,
        CancellationToken cancellationToken = default
    );

    Task<DenunciaResponseDto> DescartarAsync(
        int idDenuncia,
        int idAvaliador,
        DescartarDenunciaRequestDto request,
        CancellationToken cancellationToken = default
    );
}
