using Domain.Dtos.Diario.Commands;
using Domain.Dtos.Diario.Respost;

namespace Domain.Interfaces.Repository;

public interface IDiarioRepository
{
    Task<IReadOnlyList<RegistroDiarioRespostDto>> ListarPorUsuarioAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );
    Task<RegistroDiarioRespostDto?> ObterPorUsuarioEJogoAsync(
        int idUsuario,
        int idJogo,
        CancellationToken cancellationToken = default
    );
    Task<RegistroDiarioRespostDto> SalvarOuAtualizarAsync(
        SalvarAvaliacaoDiarioCommandDto command,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Apaga a nota de fogueiras do registro do diário (o jogo continua no diário).
    /// </summary>
    Task RemoverNotaAsync(int idUsuario, int idJogo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Notas que sobraram de reviews apagadas antes de a exclusão passar a levar a nota junto.
    /// </summary>
    Task<IReadOnlyList<NotaOrfaRespostDto>> ListarNotasOrfasAsync(
        CancellationToken cancellationToken = default
    );
}
