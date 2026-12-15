using Domain.Dtos.Catalogo;
using Domain.Dtos.Catalogo.Respost;
using Domain.Dtos.Loggers.Respost;
using Domain.Enum;
using Domain.Regras;

namespace Application.Strategies.Algoritmos;

public class ContextoCuradoria
{
    /// <summary>Peso do "prior" da média bayesiana: equivale a C avaliações fictícias na média global.</summary>
    public const double PesoPriorBayesiano = 5.0;

    /// <summary>Média neutra usada quando a comunidade ainda não tem avaliações suficientes.</summary>
    public const double MediaNeutraFogueiras = 3.0;

    private double? _mediaGlobalCalculada;

    public IReadOnlyDictionary<int, JogoLoggerRespostDto> JogoLoggersPorJogo { get; init; } =
        new Dictionary<int, JogoLoggerRespostDto>();
    public IReadOnlyDictionary<Generos, GeneroLoggerRespostDto> GeneroLoggers { get; init; } =
        new Dictionary<Generos, GeneroLoggerRespostDto>();
    public IReadOnlyDictionary<int, OfertaJogoSteamDto> OfertasPorSteamAppId { get; init; } =
        new Dictionary<int, OfertaJogoSteamDto>();

    /// <summary>Engajamento recente por jogo com decaimento exponencial (eventos antigos perdem força).</summary>
    public IReadOnlyDictionary<int, double> CalorRecentePorJogo { get; init; } =
        new Dictionary<int, double>();

    /// <summary>Engajamento recente agregado por gênero, com o mesmo decaimento temporal.</summary>
    public IReadOnlyDictionary<Generos, double> CalorRecentePorGenero { get; init; } =
        new Dictionary<Generos, double>();

    /// <summary>Média de fogueiras de toda a comunidade (prior da média bayesiana).</summary>
    public double MediaGlobalFogueiras
    {
        get
        {
            _mediaGlobalCalculada ??= CalcularMediaGlobal(JogoLoggersPorJogo.Values);
            return _mediaGlobalCalculada.Value;
        }
        init => _mediaGlobalCalculada = value;
    }

    public bool PossuiSinaisRecentes =>
        CalorRecentePorJogo.Count > 0 || CalorRecentePorGenero.Count > 0;

    /// <summary>Cria uma cópia do contexto trocando apenas as ofertas (preserva loggers, calor e média global).</summary>
    public ContextoCuradoria ComOfertas(IReadOnlyDictionary<int, OfertaJogoSteamDto> ofertas)
    {
        return new ContextoCuradoria
        {
            JogoLoggersPorJogo = JogoLoggersPorJogo,
            GeneroLoggers = GeneroLoggers,
            OfertasPorSteamAppId = ofertas,
            CalorRecentePorJogo = CalorRecentePorJogo,
            CalorRecentePorGenero = CalorRecentePorGenero,
            MediaGlobalFogueiras = MediaGlobalFogueiras,
        };
    }

    public JogoLoggerRespostDto? ObterJogoLogger(int idJogo)
    {
        return JogoLoggersPorJogo.TryGetValue(idJogo, out var logger) ? logger : null;
    }

    public OfertaJogoSteamDto? ObterOferta(int steamAppId)
    {
        return OfertasPorSteamAppId.TryGetValue(steamAppId, out var oferta) ? oferta : null;
    }

    public double ObterCalorJogo(int idJogo)
    {
        return CalorRecentePorJogo.TryGetValue(idJogo, out var calor) ? calor : 0.0;
    }

    public double CalcularCalorGenerosDoJogo(JogoCatalogoRespostDto jogo)
    {
        if (jogo.Generos.Count == 0)
        {
            return 0.0;
        }

        return jogo.Generos.Average(g =>
            CalorRecentePorGenero.TryGetValue(g, out var calor) ? calor : 0.0
        );
    }

    /// <summary>
    /// Média simples usada para exibição (o que o usuário vê na tela).
    /// </summary>
    public static double CalcularMediaFogueiras(JogoLoggerRespostDto? logger)
    {
        if (logger is null)
        {
            return 0.0;
        }

        var divisor = ObterTotalAvaliacoes(logger);
        if (divisor == 0)
        {
            return logger.MediaFogueiras > 0
                ? Math.Round(Math.Clamp(logger.MediaFogueiras, 0.0, 5.0), 2)
                : 0.0;
        }

        var media = logger.SomaFogueiras / divisor;
        return Math.Round(Math.Clamp(media, 0.0, 5.0), 2);
    }

    /// <summary>
    /// Média bayesiana usada para ranquear: (C·m + soma) / (C + n).
    /// Um jogo com 1 avaliação 5.0 não passa mais na frente de um jogo com 200 avaliações 4.6,
    /// porque poucas avaliações ficam "puxadas" para a média global até acumularem evidência.
    /// </summary>
    public static double CalcularMediaBayesiana(
        JogoLoggerRespostDto? logger,
        double mediaGlobal = MediaNeutraFogueiras
    )
    {
        var prior = Math.Clamp(mediaGlobal, 0.0, 5.0);
        if (logger is null)
        {
            return prior;
        }

        var total = (double)ObterTotalAvaliacoes(logger);
        var soma = logger.SomaFogueiras;

        if (total == 0 && logger.MediaFogueiras > 0)
        {
            total = 1;
            soma = logger.MediaFogueiras;
        }

        return Math.Clamp(
            ((PesoPriorBayesiano * prior) + soma) / (PesoPriorBayesiano + total),
            0.0,
            5.0
        );
    }

    public double CalcularMediaBayesianaJogo(int idJogo)
    {
        return CalcularMediaBayesiana(ObterJogoLogger(idJogo), MediaGlobalFogueiras);
    }

    /// <summary>
    /// Força de engajamento de um jogo. Contadores passam por saturação logarítmica e a nota usa média bayesiana,
    /// então nenhum sinal isolado (ex.: um jogo com muitas curtidas) engole os demais.
    /// </summary>
    public static double CalcularForcaJogoLogger(
        JogoLoggerRespostDto? logger,
        double mediaGlobal = MediaNeutraFogueiras
    )
    {
        if (logger is null)
        {
            return 0.0;
        }

        var possuiAvaliacoes = ObterTotalAvaliacoes(logger) > 0 || logger.MediaFogueiras > 0;
        var notaComunidade = possuiAvaliacoes
            ? CalcularMediaBayesiana(logger, mediaGlobal) * 10.0
            : 0.0;

        return (PontuacaoEngajamentoRegra.Saturar(logger.PresencaFavoritos) * 6.0)
            + (PontuacaoEngajamentoRegra.Saturar(logger.PresencaPost) * 5.0)
            + notaComunidade
            + (PontuacaoEngajamentoRegra.Saturar(logger.PresencaPretendeJogar) * 3.0)
            + (PontuacaoEngajamentoRegra.Saturar(logger.PresencaComentario) * 2.0)
            + (PontuacaoEngajamentoRegra.Saturar(logger.QuantidadeCurtida) * 1.5);
    }

    public static double CalcularForcaGeneroLogger(GeneroLoggerRespostDto? logger)
    {
        if (logger is null)
        {
            return 0.0;
        }

        return (PontuacaoEngajamentoRegra.Saturar(logger.PresencaFavoritos) * 5.0)
            + (PontuacaoEngajamentoRegra.Saturar(logger.PresencaPost) * 4.0)
            + (PontuacaoEngajamentoRegra.Saturar(logger.PresencaPretendeJogar) * 3.0)
            + (PontuacaoEngajamentoRegra.Saturar(logger.PresencaComentario) * 2.0)
            + (PontuacaoEngajamentoRegra.Saturar(logger.QuantidadeCurtida) * 1.0);
    }

    public static double CalcularForcaUsuarioLogger(UsuarioLoggerRespostDto? logger)
    {
        if (logger is null)
        {
            return 0.0;
        }

        return PontuacaoEngajamentoRegra.CalcularPontuacaoUsuario(
            logger.CurtidasRecebidas,
            logger.PresencaPost,
            logger.QuantidadeSeguidores,
            logger.PresencaComentario,
            logger.PresencaFavoritos,
            logger.PossuiFotoPerfil,
            logger.UltimaAtualizacao
        );
    }

    public static double CalcularForcaUsuarioLogger(
        ulong curtidasRecebidas,
        ulong presencaPost,
        ulong quantidadeSeguidores,
        ulong presencaComentario,
        ulong presencaFavoritos,
        bool possuiFotoPerfil,
        DateTime? ultimaAtividadeUtc = null
    )
    {
        return PontuacaoEngajamentoRegra.CalcularPontuacaoUsuario(
            curtidasRecebidas,
            presencaPost,
            quantidadeSeguidores,
            presencaComentario,
            presencaFavoritos,
            possuiFotoPerfil,
            ultimaAtividadeUtc
        );
    }

    public double CalcularAfinidadeGenerosDoJogo(JogoCatalogoRespostDto jogo)
    {
        if (jogo.Generos.Count == 0)
        {
            return 0.0;
        }

        double soma = 0.0;

        foreach (var genero in jogo.Generos)
        {
            GeneroLoggers.TryGetValue(genero, out var logger);
            soma += CalcularForcaGeneroLogger(logger);
        }

        return soma / jogo.Generos.Count;
    }

    private static ulong ObterTotalAvaliacoes(JogoLoggerRespostDto logger)
    {
        return logger.TotalAvaliacoes > 0 ? logger.TotalAvaliacoes : logger.PresencaPost;
    }

    private static double CalcularMediaGlobal(IEnumerable<JogoLoggerRespostDto> loggers)
    {
        double soma = 0.0;
        double total = 0.0;

        foreach (var logger in loggers)
        {
            var n = ObterTotalAvaliacoes(logger);
            if (n == 0)
            {
                continue;
            }

            soma += logger.SomaFogueiras;
            total += n;
        }

        return total > 0 ? Math.Clamp(soma / total, 0.0, 5.0) : MediaNeutraFogueiras;
    }
}
