using Application.Utils;
using Domain.Dtos.Recomendacao.Respost;
using Domain.Enum;

namespace Test.Application.Utils;

public class MotorFiltragemColaborativaTests
{
    private const int JogoA = 1;
    private const int JogoB = 2;
    private const int JogoC = 3;
    private const int JogoD = 4;

    private static InteracaoUsuarioJogoRespostDto Curtiu(
        int idUsuario,
        int idJogo,
        double nota = 4.5,
        bool favorito = false
    ) =>
        new()
        {
            IdUsuario = idUsuario,
            IdJogo = idJogo,
            Jogado = true,
            Status = StatusJornada.Zerado,
            Nota = nota,
            Favorito = favorito,
            DataAtualizacao = DateTime.UtcNow,
        };

    private static InteracaoUsuarioJogoRespostDto Abandonou(int idUsuario, int idJogo) =>
        new()
        {
            IdUsuario = idUsuario,
            IdJogo = idJogo,
            Jogado = true,
            Status = StatusJornada.Abandonado,
            Nota = 1.0,
            DataAtualizacao = DateTime.UtcNow,
        };

    [Fact]
    public void ObterJogosSimilares_QuemCurtiuAAlsoCurtiuB_IgnoraJogoQueAsPessoasAbandonaram()
    {
        var motor = new MotorFiltragemColaborativa([
            Curtiu(1, JogoA),
            Curtiu(1, JogoB),
            Abandonou(1, JogoC),
            Curtiu(2, JogoA),
            Curtiu(2, JogoB),
            Abandonou(2, JogoC),
            Curtiu(3, JogoA),
            Curtiu(3, JogoB),
            Curtiu(4, JogoD),
        ]);

        var similares = motor.ObterJogosSimilares(JogoA, 10);

        Assert.Equal(JogoB, similares[0].IdJogo);
        Assert.Equal(3, similares[0].UsuariosEmComum);
        Assert.DoesNotContain(similares, s => s.IdJogo == JogoC);
        Assert.DoesNotContain(similares, s => s.IdJogo == JogoD);
    }

    [Fact]
    public void ObterJogosSimilares_EncolhimentoFazParComMaisGenteEmComumVencerParComUmaPessoaSo()
    {
        var motor = new MotorFiltragemColaborativa([
            Curtiu(1, JogoA),
            Curtiu(1, JogoB),
            Curtiu(2, JogoA),
            Curtiu(2, JogoB),
            Curtiu(3, JogoA),
            Curtiu(3, JogoB),
            Curtiu(4, JogoA),
            Curtiu(4, JogoC),
        ]);

        var similares = motor.ObterJogosSimilares(JogoA, 10);

        Assert.Equal(JogoB, similares[0].IdJogo);
        Assert.True(
            similares[0].Similaridade > similares.Single(s => s.IdJogo == JogoC).Similaridade
        );
    }

    [Fact]
    public void RecomendarParaUsuario_SugereJogoDeQuemTemOsMesmosJogos_ComMotivoENaoRepeteOQueEleJaTem()
    {
        var motor = new MotorFiltragemColaborativa([
            Curtiu(1, JogoA),
            Curtiu(1, JogoB),
            Curtiu(2, JogoA),
            Curtiu(2, JogoB),
            Curtiu(3, JogoC),
            Curtiu(3, JogoD),
            Curtiu(9, JogoA, favorito: true),
        ]);

        var recomendacoes = motor.RecomendarParaUsuario(motor.ObterPesosUsuario(9), 5);

        Assert.Single(recomendacoes);
        Assert.Equal(JogoB, recomendacoes[0].IdJogo);
        Assert.Equal(JogoA, recomendacoes[0].IdJogoMotivo);
    }

    [Fact]
    public void CalcularCompatibilidade_GostosIguaisComMuitosJogosVencemGostosOpostosEPoucosJogos()
    {
        var jogos = Enumerable.Range(1, 6).ToList();
        var pesosA = jogos.ToDictionary(j => j, j => j % 2 == 0 ? 5.0 : -2.0);
        var pesosIguais = jogos.ToDictionary(j => j, j => j % 2 == 0 ? 4.0 : -2.5);
        var pesosOpostos = jogos.ToDictionary(j => j, j => j % 2 == 0 ? -2.0 : 5.0);
        var pesosUmJogo = new Dictionary<int, double>
        {
            [2] = 5.0,
            [100] = 3.0,
            [101] = 3.0,
        };

        var iguais = MotorFiltragemColaborativa.CalcularCompatibilidade(2, pesosA, pesosIguais);
        var opostos = MotorFiltragemColaborativa.CalcularCompatibilidade(3, pesosA, pesosOpostos);
        var umJogo = MotorFiltragemColaborativa.CalcularCompatibilidade(4, pesosA, pesosUmJogo);
        var nenhum = MotorFiltragemColaborativa.CalcularCompatibilidade(
            5,
            pesosA,
            new Dictionary<int, double> { [50] = 4.0 }
        );

        Assert.True(iguais.Percentual >= 80, $"esperado >= 80, obtido {iguais.Percentual}");
        Assert.True(opostos.Percentual < 40, $"esperado < 40, obtido {opostos.Percentual}");
        Assert.True(umJogo.Percentual < iguais.Percentual);
        Assert.Equal(6, iguais.TotalJogosEmComum);
        Assert.Equal(0, nenhum.Percentual);
        Assert.Empty(nenhum.IdsJogosEmComum);
    }

    [Fact]
    public void ObterUsuariosCompativeis_IgnoraOProprioUsuarioEQuemEleJaSegue()
    {
        var motor = new MotorFiltragemColaborativa([
            Curtiu(1, JogoA),
            Curtiu(1, JogoB),
            Curtiu(1, JogoC),
            Curtiu(2, JogoA),
            Curtiu(2, JogoB),
            Curtiu(2, JogoC),
            Curtiu(3, JogoA),
            Curtiu(3, JogoB),
            Curtiu(3, JogoC),
            Curtiu(4, JogoD),
        ]);

        var compativeis = motor.ObterUsuariosCompativeis(
            1,
            motor.ObterPesosUsuario(1),
            new HashSet<int> { 3 },
            10,
            0
        );

        Assert.Single(compativeis);
        Assert.Equal(2, compativeis[0].IdUsuario);
        Assert.Equal(3, compativeis[0].TotalJogosEmComum);
    }
}
