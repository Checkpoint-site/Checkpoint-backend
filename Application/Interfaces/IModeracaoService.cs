using Application.Dtos.Moderacao.Requests;
using Application.Dtos.Moderacao.Responses;

namespace Application.Interfaces;

public interface IModeracaoService
{
    // Moderador e Admin
    Task RemoverPostAsync(
        int idPost,
        int idAtor,
        MotivoModeracaoRequestDto request,
        CancellationToken cancellationToken = default
    );
    Task RemoverComentarioAsync(
        int idComentario,
        int idAtor,
        MotivoModeracaoRequestDto request,
        CancellationToken cancellationToken = default
    );
    Task<PostSpoilerResponseDto> AlterarSpoilerPostAsync(
        int idPost,
        int idAtor,
        AlterarSpoilerPostRequestDto request,
        CancellationToken cancellationToken = default
    );
    Task<ComentarioSpoilerResponseDto> AlterarSpoilerComentarioAsync(
        int idComentario,
        int idAtor,
        AlterarSpoilerComentarioRequestDto request,
        CancellationToken cancellationToken = default
    );
    Task<SituacaoUsuarioModeracaoResponseDto> ObterSituacaoUsuarioAsync(
        int idUsuarioAlvo,
        int idAtor,
        CancellationToken cancellationToken = default
    );
    Task<SituacaoUsuarioModeracaoResponseDto> SuspenderUsuarioAsync(
        int idUsuarioAlvo,
        int idAtor,
        SuspenderUsuarioRequestDto request,
        CancellationToken cancellationToken = default
    );
    Task<SituacaoUsuarioModeracaoResponseDto> RemoverSuspensaoAsync(
        int idUsuarioAlvo,
        int idAtor,
        CancellationToken cancellationToken = default
    );

    // Somente Admin
    Task BanirUsuarioAsync(
        int idUsuarioAlvo,
        int idAdmin,
        MotivoModeracaoRequestDto request,
        CancellationToken cancellationToken = default
    );
    Task RebaixarModeradorAsync(
        int idUsuarioAlvo,
        int idAdmin,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<AcaoModeracaoResponseDto>> ListarHistoricoAsync(
        int idAdmin,
        int limite = 50,
        int? idUsuarioAlvo = null,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<ModeradorResponseDto>> ListarModeradoresAsync(
        int idAdmin,
        CancellationToken cancellationToken = default
    );
}
