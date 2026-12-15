using Application.Dtos.Recomendacao.Responses;

namespace Application.Interfaces;

public interface IRecomendacaoService
{
    Task<RecomendacoesParaVoceResponseDto> ObterParaVoceAsync(
        int idUsuario,
        int limite = 20,
        CancellationToken cancellationToken = default
    );
    Task<JogosSimilaresResponseDto> ObterJogosSimilaresAsync(
        int steamAppId,
        int limite = 12,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<JogadorCompativelResponseDto>> ObterJogadoresCompativeisAsync(
        int idUsuario,
        int limite = 10,
        CancellationToken cancellationToken = default
    );
    Task<CompatibilidadeJogadorResponseDto> ObterCompatibilidadeAsync(
        int idUsuario,
        int idOutroUsuario,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyDictionary<int, int>> ObterMapaCompatibilidadeAsync(
        int idUsuario,
        IEnumerable<int> idsOutrosUsuarios,
        CancellationToken cancellationToken = default
    );
}
