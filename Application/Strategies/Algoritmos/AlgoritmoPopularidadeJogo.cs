using Domain.Dtos.Catalogo.Respost;
using Domain.Enum;
using Domain.Regras;

namespace Application.Strategies.Algoritmos;

/// <summary>
/// Popularidade = engajamento acumulado da Fogueira (saturado), qualidade (bayesiana + crítica),
/// prova social da Steam e um empurrão do que está quente nos últimos dias.
/// </summary>
public class AlgoritmoPopularidadeJogo : AlgoritmoCuradoriaCatalogo
{
    public override TipoAlgoritmoCuradoria TipoAlgoritmo => TipoAlgoritmoCuradoria.Popularidade;
    public override string ChaveExibicao => "popularidade";

    public override double CalcularPontuacao(
        JogoCatalogoRespostDto jogo,
        double afinidadeBusca,
        ContextoCuradoria contexto
    )
    {
        var jogoLogger = contexto.ObterJogoLogger(jogo.IdJogo);
        var engajamentoProprioJogo = ContextoCuradoria.CalcularForcaJogoLogger(
            jogoLogger,
            contexto.MediaGlobalFogueiras
        );
        var notaCritica = (jogo.NotaMetacritic ?? 65) * 0.30;
        var recomendacoesSteam = Math.Log10(Math.Max(jogo.TotalRecomendacoes, 0) + 1) * 5.0;
        var calorRecente =
            PontuacaoEngajamentoRegra.Saturar(contexto.ObterCalorJogo(jogo.IdJogo)) * 8.0;
        var desempateGenero = contexto.CalcularAfinidadeGenerosDoJogo(jogo) * 0.10;

        return (afinidadeBusca * 30.0)
            + engajamentoProprioJogo
            + notaCritica
            + recomendacoesSteam
            + calorRecente
            + desempateGenero;
    }
}
