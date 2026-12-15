using Domain.Dtos.Notificacoes.Commands;
using Domain.Dtos.Notificacoes.Respost;

namespace Domain.Interfaces.Repository;

public interface INotificacaoRepository
{
    Task<NotificacaoRespostDto> CriarAsync(
        CriarNotificacaoCommandDto command,
        CancellationToken cancellationToken = default
    );

    Task CriarEmLoteAsync(
        IEnumerable<CriarNotificacaoCommandDto> commands,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<NotificacaoRespostDto>> ListarPorUsuarioAsync(
        int idUsuario,
        bool apenasNaoLidas = false,
        int limite = 30,
        CancellationToken cancellationToken = default
    );

    Task<int> ContarNaoLidasAsync(int idUsuario, CancellationToken cancellationToken = default);

    Task<NotificacaoRespostDto?> MarcarComoLidaAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<int> MarcarTodasComoLidasAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<bool> ExcluirAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<int>> ListarIdsModeradoresEAdminsAtivosAsync(
        int? excluirUsuarioId = null,
        CancellationToken cancellationToken = default
    );

    Task<string?> ObterNomeUsuarioAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );
}
