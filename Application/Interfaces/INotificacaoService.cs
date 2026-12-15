using Application.Dtos.Notificacoes.Responses;
using Domain.Enum;

namespace Application.Interfaces;

public interface INotificacaoService
{
    Task<ResumoNotificacoesResponseDto> ObterMinhasNotificacoesAsync(
        int idUsuario,
        bool apenasNaoLidas = false,
        int limite = 30,
        bool incluirPromocoes = true,
        CancellationToken cancellationToken = default
    );

    Task<ContadorNotificacoesResponseDto> ContarNaoLidasAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<NotificacaoResponseDto> MarcarComoLidaAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<MarcarTodasLidasResponseDto> MarcarTodasComoLidasAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task ExcluirAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task NotificarCurtidaPostAsync(
        int idUsuarioAutorPost,
        int idUsuarioQueCurtiu,
        int idPost,
        string? tituloPost,
        CancellationToken cancellationToken = default
    );

    Task NotificarComentarioPostAsync(
        int idUsuarioAutorPost,
        int idUsuarioQueComentou,
        int idPost,
        string? nomeAutorComentario,
        string? tituloPost,
        string trechoComentario,
        CancellationToken cancellationToken = default
    );

    Task NotificarCurtidaComentarioAsync(
        int idUsuarioAutorComentario,
        int idUsuarioQueCurtiu,
        int idPost,
        int idComentario,
        string? trechoComentario,
        CancellationToken cancellationToken = default
    );

    Task NotificarNovaSolicitacaoModeradorAsync(
        int idSolicitacao,
        int idUsuarioSolicitante,
        string? nomeSolicitante,
        CancellationToken cancellationToken = default
    );

    Task NotificarStatusSolicitacaoModeradorAsync(
        int idSolicitacao,
        int idUsuarioSolicitante,
        int idAvaliador,
        string? nomeAvaliador,
        StatusSolicitacaoModerador novoStatus,
        string? motivoRecusa = null,
        CancellationToken cancellationToken = default
    );

    Task NotificarRebaixamentoModeradorAsync(
        int idUsuarioAlvo,
        int idAdmin,
        CancellationToken cancellationToken = default
    );

    Task NotificarNovoSeguidorAsync(
        int idUsuarioSeguido,
        int idUsuarioSeguidor,
        CancellationToken cancellationToken = default
    );

    Task NotificarSpoilerAlteradoPostAsync(
        int idUsuarioAutorPost,
        int idAvaliador,
        int idPost,
        string? tituloPost,
        bool temSpoiler,
        CancellationToken cancellationToken = default
    );
}
