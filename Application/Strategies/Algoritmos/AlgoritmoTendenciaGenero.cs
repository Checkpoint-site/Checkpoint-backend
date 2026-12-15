using Domain.Dtos.Catalogo.Respost;
using Domain.Enum;
using Domain.Regras;

namespace Application.Strategies.Algoritmos;

/// <summary>
/// Tendência = o que está esquentando AGORA. Usa o "calor" com decaimento exponencial
/// (meia-vida de 7 dias) do jogo e dos seus gêneros. O engajamento acumulado de gênero
/// só pesa forte quando ainda não existem sinais recentes (comunidade pequena).
/// </summary>
public class AlgoritmoTendenciaGenero : AlgoritmoCuradoriaCatalogo
{
    public override TipoAlgoritmoCuradoria TipoAlgoritmo => TipoAlgoritmoCuradoria.Tendencia;
    public override string ChaveExibicao => "tendencia";

    public override double CalcularPontuacao(
        JogoCatalogoRespostDto jogo,
        double afinidadeBusca,
        ContextoCuradoria contexto
    )
    {
        var calorJogo =
            PontuacaoEngajamentoRegra.Saturar(contexto.ObterCalorJogo(jogo.IdJogo)) * 12.0;
        var calorGeneros =
            PontuacaoEngajamentoRegra.Saturar(contexto.CalcularCalorGenerosDoJogo(jogo)) * 6.0;
        var pesoGeneroAcumulado = contexto.PossuiSinaisRecentes ? 0.4 : 1.0;
        var afinidadeGeneroAcumulada =
            contexto.CalcularAfinidadeGenerosDoJogo(jogo) * pesoGeneroAcumulado;
        var jogoLogger = contexto.ObterJogoLogger(jogo.IdJogo);
        var engajamentoJogo =
            ContextoCuradoria.CalcularForcaJogoLogger(jogoLogger, contexto.MediaGlobalFogueiras)
            * 0.15;
        var notaCritica = (jogo.NotaMetacritic ?? 60) * 0.15;

        return (afinidadeBusca * 25.0)
            + calorJogo
            + calorGeneros
            + afinidadeGeneroAcumulada
            + engajamentoJogo
            + notaCritica;
    }
}
