namespace Domain.Regras;

/// <summary>
/// Regras puras de pontuação de engajamento compartilhadas entre camadas.
/// Contadores crescem sem limite, então todos passam por saturação logarítmica:
/// o 1º like vale muito mais que o 1001º, e nenhum sinal isolado domina a fórmula.
/// </summary>
public static class PontuacaoEngajamentoRegra
{
    public const double MeiaVidaAtividadeUsuarioDias = 30.0;

    public static double Saturar(double valor) => valor <= 0 ? 0.0 : Math.Log(1.0 + valor);

    public static double FatorDecaimento(
        DateTime dataEventoUtc,
        DateTime agoraUtc,
        double meiaVidaDias
    )
    {
        if (meiaVidaDias <= 0)
        {
            return 1.0;
        }

        var idadeDias = Math.Max(0.0, (agoraUtc - dataEventoUtc).TotalDays);
        return Math.Pow(0.5, idadeDias / meiaVidaDias);
    }

    /// <summary>
    /// Pontuação de relevância de um jogador da comunidade. A foto de perfil vale um bônus pequeno
    /// (antes valia mais que 3 posts) e a pontuação perde força quando o jogador some.
    /// </summary>
    public static double CalcularPontuacaoUsuario(
        ulong curtidasRecebidas,
        ulong presencaPost,
        ulong quantidadeSeguidores,
        ulong presencaComentario,
        ulong presencaFavoritos,
        bool possuiFotoPerfil,
        DateTime? ultimaAtividadeUtc = null,
        DateTime? agoraUtc = null
    )
    {
        const double bonusFotoPerfil = 2.0;

        var bruto =
            (Saturar(curtidasRecebidas) * 8.0)
            + (Saturar(presencaPost) * 10.0)
            + (Saturar(quantidadeSeguidores) * 6.0)
            + (Saturar(presencaComentario) * 4.0)
            + (Saturar(presencaFavoritos) * 2.0)
            + (possuiFotoPerfil ? bonusFotoPerfil : 0.0);

        if (ultimaAtividadeUtc is null || ultimaAtividadeUtc == default(DateTime))
        {
            return bruto;
        }

        var fatorRecencia = FatorDecaimento(
            ultimaAtividadeUtc.Value,
            agoraUtc ?? DateTime.UtcNow,
            MeiaVidaAtividadeUsuarioDias
        );
        return bruto * (0.5 + (0.5 * fatorRecencia));
    }
}
