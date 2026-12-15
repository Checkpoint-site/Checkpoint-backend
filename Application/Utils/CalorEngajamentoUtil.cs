using Domain.Dtos.Recomendacao.Respost;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;
using Domain.Regras;

namespace Application.Utils;

/// <summary>
/// Calor recente = soma dos eventos de engajamento ponderados por decaimento exponencial.
/// Um evento de hoje vale 1x, de 7 dias atrás 0,5x, de 14 dias 0,25x... Abandonos esfriam o jogo.
/// </summary>
public static class CalorEngajamentoUtil
{
    public const double MeiaVidaDias = 7.0;
    public const int JanelaDias = 45;
    public const string ChaveCache = "curadoria:calor-recente:v1";
    public static readonly TimeSpan TtlCache = TimeSpan.FromMinutes(5);

    public record SinaisRecentes
    {
        public Dictionary<int, double> PorJogo { get; init; } = [];
        public Dictionary<string, double> PorGenero { get; init; } = [];

        public IReadOnlyDictionary<Generos, double> ObterPorGenero()
        {
            var resultado = new Dictionary<Generos, double>();
            foreach (var (chave, valor) in PorGenero)
            {
                if (System.Enum.TryParse<Generos>(chave, out var genero))
                {
                    resultado[genero] = valor;
                }
            }

            return resultado;
        }
    }

    public static double PesoEvento(EventoEngajamentoJogoRespostDto evento) =>
        evento.Tipo switch
        {
            TipoEventoEngajamento.Review => 3.0
                + ((Math.Clamp(evento.Nota ?? 3.0, 0.0, 5.0) - 3.0) * 0.5),
            TipoEventoEngajamento.Zerado => 2.0,
            TipoEventoEngajamento.RegistroDiario => 1.2,
            TipoEventoEngajamento.CurtidaReview => 0.6,
            TipoEventoEngajamento.Abandonado => -1.5,
            _ => 0.0,
        };

    public static SinaisRecentes Calcular(
        IEnumerable<EventoEngajamentoJogoRespostDto> eventos,
        IReadOnlyDictionary<int, IReadOnlyList<Generos>> generosPorJogo,
        DateTime agoraUtc
    )
    {
        var porJogo = new Dictionary<int, double>();

        foreach (var evento in eventos)
        {
            var contribuicao =
                PesoEvento(evento)
                * PontuacaoEngajamentoRegra.FatorDecaimento(
                    evento.DataEvento,
                    agoraUtc,
                    MeiaVidaDias
                );
            porJogo[evento.IdJogo] = porJogo.GetValueOrDefault(evento.IdJogo) + contribuicao;
        }

        var porJogoPositivo = porJogo
            .Where(kv => kv.Value > 0)
            .ToDictionary(kv => kv.Key, kv => Math.Round(kv.Value, 4));

        var porGenero = new Dictionary<string, double>();
        foreach (var (idJogo, calor) in porJogoPositivo)
        {
            if (!generosPorJogo.TryGetValue(idJogo, out var generos))
            {
                continue;
            }

            foreach (var genero in generos)
            {
                var chave = genero.ToString();
                porGenero[chave] = porGenero.GetValueOrDefault(chave) + calor;
            }
        }

        return new SinaisRecentes { PorJogo = porJogoPositivo, PorGenero = porGenero };
    }

    /// <summary>
    /// Carrega os sinais recentes com cache curto no Redis. Falhas viram "sem sinais" para nunca derrubar a vitrine.
    /// </summary>
    public static async Task<SinaisRecentes> CarregarAsync(
        IRecomendacaoRepository recomendacaoRepository,
        ICatalogoRepository catalogoRepository,
        ICatalogoCacheService cacheService,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var emCache = await cacheService.ObterAsync<SinaisRecentes>(
                ChaveCache,
                cancellationToken
            );
            if (emCache is not null)
            {
                return emCache;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Cache indisponível: calcula direto.
        }

        var agora = DateTime.UtcNow;
        var eventos = await recomendacaoRepository.ListarEventosRecentesAsync(
            agora.AddDays(-JanelaDias),
            cancellationToken
        );
        if (eventos.Count == 0)
        {
            return new SinaisRecentes();
        }

        var jogos = await catalogoRepository.ObterPorIdsAsync(
            eventos.Select(e => e.IdJogo).Distinct(),
            cancellationToken
        );
        var generosPorJogo = jogos.ToDictionary(j => j.IdJogo, j => j.Generos);
        var sinais = Calcular(eventos, generosPorJogo, agora);

        try
        {
            await cacheService.SalvarAsync(ChaveCache, sinais, TtlCache, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Ignora falha de escrita no cache.
        }

        return sinais;
    }
}
