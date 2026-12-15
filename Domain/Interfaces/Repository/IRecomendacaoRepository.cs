using Domain.Dtos.Recomendacao.Respost;

namespace Domain.Interfaces.Repository;

public interface IRecomendacaoRepository
{
    Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ListarInteracoesAsync(
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ListarInteracoesUsuarioAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<EventoEngajamentoJogoRespostDto>> ListarEventosRecentesAsync(
        DateTime desdeUtc,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<int>> ListarIdsSeguindoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<UsuarioResumoRecomendacaoRespostDto>> ObterUsuariosPorIdsAsync(
        IEnumerable<int> idsUsuarios,
        CancellationToken cancellationToken = default
    );
}
