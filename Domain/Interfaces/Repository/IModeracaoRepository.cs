using Domain.Dtos.Moderacao.Respost;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Model;

namespace Domain.Interfaces.Repository;

public interface IModeracaoRepository
{
    /// <summary>Usuário rastreado (alterações são gravadas em <see cref="RegistrarAsync"/>).</summary>
    Task<Usuario?> ObterUsuarioAsync(int idUsuario, CancellationToken cancellationToken = default);

    Task<Post?> ObterPostAsync(int idPost, CancellationToken cancellationToken = default);

    Task<Comentario?> ObterComentarioAsync(
        int idComentario,
        CancellationToken cancellationToken = default
    );

    /// <summary>Última solicitação aprovada do usuário, rastreada.</summary>
    Task<SolicitacaoModerador?> ObterUltimaSolicitacaoAprovadaAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<int>> ListarIdsAdminsAtivosAsync(
        int? excluirUsuarioId = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Grava numa única transação as alterações pendentes das entidades rastreadas,
    /// o registro da ação e as notificações geradas por ela.
    /// </summary>
    Task RegistrarAsync(
        AcaoModeracao acao,
        IReadOnlyList<CriarNotificacaoCommandDto> notificacoes,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<AcaoModeracaoRespostDto>> ListarHistoricoAsync(
        int limite,
        int? idUsuarioAlvo = null,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<ModeradorRespostDto>> ListarModeradoresAsync(
        CancellationToken cancellationToken = default
    );
}
