using Application.Dtos.Catalogo.Limpeza;

namespace Application.Interfaces;

public interface ILimpezaCatalogoService
{
    /// <summary>Somente leitura: consulta o tipo de cada jogo salvo e lista o que não é jogo.</summary>
    Task<RelatorioVerificacaoCatalogoResponseDto> VerificarAsync(
        VerificarCatalogoRequestDto request,
        CancellationToken cancellationToken = default
    );

    /// <summary>Revalida cada SteamAppId na Steam e remove os que não são jogo e não possuem vínculos.</summary>
    Task<ResultadoRemocaoCatalogoResponseDto> RemoverNaoJogosAsync(
        IReadOnlyList<int> steamAppIds,
        CancellationToken cancellationToken = default
    );
}
