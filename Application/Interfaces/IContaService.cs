using Application.Dtos.Conta.Requests;
using Application.Dtos.Conta.Responses;

namespace Application.Interfaces;

public interface IContaService
{
    Task AlterarSenhaAsync(
        int idUsuario,
        AlterarSenhaRequestDto request,
        CancellationToken cancellationToken = default
    );

    Task<SolicitarTrocaEmailResponseDto> SolicitarTrocaEmailAsync(
        int idUsuario,
        SolicitarTrocaEmailRequestDto request,
        CancellationToken cancellationToken = default
    );

    Task<TrocaEmailResponseDto> ConfirmarTrocaEmailAsync(
        int idUsuario,
        ConfirmarTrocaEmailRequestDto request,
        CancellationToken cancellationToken = default
    );

    Task ExcluirContaAsync(
        int idUsuario,
        ExcluirContaRequestDto request,
        CancellationToken cancellationToken = default
    );
}
