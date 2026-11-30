using Domain.Dtos.Catalogo.Limpeza;
using Domain.Enum;

namespace Domain.Interfaces.Repository;

public interface ILimpezaCatalogoRepository
{
    Task<IReadOnlyList<JogoVerificacaoLimpezaDto>> ListarLoteAsync(
        int aPartirDeIdJogo,
        int tamanhoLote,
        CancellationToken cancellationToken = default);

    Task<JogoVerificacaoLimpezaDto?> ObterPorSteamAppIdAsync(
        int steamAppId,
        CancellationToken cancellationToken = default);

    Task<bool> PossuiVinculosAsync(
        int idJogo,
        CancellationToken cancellationToken = default);

    Task<ResultadoRemocaoJogo> RemoverSeSemVinculosAsync(
        int idJogo,
        CancellationToken cancellationToken = default);
}
