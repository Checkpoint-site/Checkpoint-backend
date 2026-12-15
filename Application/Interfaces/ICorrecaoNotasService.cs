using Domain.Dtos.Diario.Respost;

namespace Application.Interfaces;

public interface ICorrecaoNotasService
{
    Task<IReadOnlyList<NotaOrfaRespostDto>> ListarNotasOrfasAsync(
        CancellationToken cancellationToken = default
    );

    /// <summary>Apaga as notas órfãs e recalcula as médias dos jogos e usuários afetados.</summary>
    Task<int> CorrigirAsync(CancellationToken cancellationToken = default);
}
