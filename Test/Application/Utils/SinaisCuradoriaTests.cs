using Application.Strategies.Algoritmos;
using Application.Utils;
using Domain.Dtos.Catalogo.Respost;
using Domain.Dtos.Loggers.Respost;
using Domain.Dtos.Recomendacao.Respost;
using Domain.Enum;
using Domain.Regras;

namespace Test.Application.Utils;

public class SinaisCuradoriaTests
{
    [Fact]
    public void MediaBayesiana_PoucasAvaliacoesPerfeitasNaoVencemMuitasAvaliacoesOtimas()
    {
        var umaAvaliacaoNota5 = new JogoLoggerRespostDto
        {
            IdJogo = 1,
            SomaFogueiras = 5.0,
            TotalAvaliacoes = 1,
        };
        var duzentasAvaliacoes46 = new JogoLoggerRespostDto
        {
            IdJogo = 2,
            SomaFogueiras = 4.6 * 200,
            TotalAvaliacoes = 200,
        };

        var notaPoucas = ContextoCuradoria.CalcularMediaBayesiana(
            umaAvaliacaoNota5,
            mediaGlobal: 3.5
        );
        var notaMuitas = ContextoCuradoria.CalcularMediaBayesiana(
            duzentasAvaliacoes46,
            mediaGlobal: 3.5
        );

        Assert.True(notaMuitas > notaPoucas);
        Assert.Equal(5.0, ContextoCuradoria.CalcularMediaFogueiras(umaAvaliacaoNota5));
        Assert.Equal(3.5, ContextoCuradoria.CalcularMediaBayesiana(null, 3.5));
    }

    [Fact]
    public void ForcaJogoLogger_ContadoresSaturam_DezVezesMaisCurtidasNaoGeramDezVezesMaisPontos()
    {
        var pouco = new JogoLoggerRespostDto { IdJogo = 1, QuantidadeCurtida = 10 };
        var muito = new JogoLoggerRespostDto { IdJogo = 2, QuantidadeCurtida = 100 };

        var forcaPouco = ContextoCuradoria.CalcularForcaJogoLogger(pouco);
        var forcaMuito = ContextoCuradoria.CalcularForcaJogoLogger(muito);

        Assert.True(forcaMuito > forcaPouco);
        Assert.True(forcaMuito < forcaPouco * 2.5);
    }

    [Fact]
    public void PontuacaoUsuario_JogadorInativoPerdeForcaParaJogadorAtivoComMesmosNumeros()
    {
        var agora = DateTime.UtcNow;
        var ativo = PontuacaoEngajamentoRegra.CalcularPontuacaoUsuario(
            10,
            5,
            3,
            2,
            1,
            true,
            agora.AddDays(-1),
            agora
        );
        var sumido = PontuacaoEngajamentoRegra.CalcularPontuacaoUsuario(
            10,
            5,
            3,
            2,
            1,
            true,
            agora.AddDays(-120),
            agora
        );

        Assert.True(ativo > sumido);
        Assert.True(sumido > 0);
    }

    [Fact]
    public void CalorEngajamento_EventosRecentesValemMaisQueAntigos_EAbandonosEsfriamOJogo()
    {
        var agora = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        var eventos = new List<EventoEngajamentoJogoRespostDto>
        {
            new()
            {
                IdJogo = 1,
                Tipo = TipoEventoEngajamento.Review,
                DataEvento = agora.AddHours(-2),
                Nota = 4.5,
            },
            new()
            {
                IdJogo = 2,
                Tipo = TipoEventoEngajamento.Review,
                DataEvento = agora.AddDays(-21),
                Nota = 4.5,
            },
            new()
            {
                IdJogo = 3,
                Tipo = TipoEventoEngajamento.Abandonado,
                DataEvento = agora.AddHours(-1),
            },
            new()
            {
                IdJogo = 3,
                Tipo = TipoEventoEngajamento.Abandonado,
                DataEvento = agora.AddHours(-1),
            },
            new()
            {
                IdJogo = 3,
                Tipo = TipoEventoEngajamento.RegistroDiario,
                DataEvento = agora.AddHours(-1),
            },
        };

        var generos = new Dictionary<int, IReadOnlyList<Generos>>
        {
            [1] = [Generos.Rpg],
            [2] = [Generos.Corrida],
        };

        var sinais = CalorEngajamentoUtil.Calcular(eventos, generos, agora);

        Assert.True(sinais.PorJogo[1] > sinais.PorJogo[2] * 6);
        Assert.False(sinais.PorJogo.ContainsKey(3));
        Assert.True(
            sinais.ObterPorGenero()[Generos.Rpg] > sinais.ObterPorGenero()[Generos.Corrida]
        );
    }

    [Fact]
    public void AlgoritmoTendencia_ComSinaisRecentes_JogoQueEsquentouEstaSemanaVenceGeneroPopularAntigo()
    {
        var jogoGeneroPopular = new JogoCatalogoRespostDto
        {
            IdJogo = 1,
            SteamAppId = 10,
            Nome = "RPG Antigo",
            Descricao = "d",
            Imagem = "i",
            Desenvolvedora = "d",
            Publicadora = "p",
            Generos = [Generos.Rpg],
            NotaMetacritic = 80,
        };
        var jogoAquecido = new JogoCatalogoRespostDto
        {
            IdJogo = 2,
            SteamAppId = 20,
            Nome = "Corrida Do Momento",
            Descricao = "d",
            Imagem = "i",
            Desenvolvedora = "d",
            Publicadora = "p",
            Generos = [Generos.Corrida],
            NotaMetacritic = 80,
        };

        var contexto = new ContextoCuradoria
        {
            GeneroLoggers = new Dictionary<Generos, GeneroLoggerRespostDto>
            {
                [Generos.Rpg] = new()
                {
                    Genero = Generos.Rpg,
                    PresencaFavoritos = 80,
                    PresencaPost = 60,
                },
            },
            CalorRecentePorJogo = new Dictionary<int, double> { [2] = 25.0 },
            CalorRecentePorGenero = new Dictionary<Generos, double> { [Generos.Corrida] = 25.0 },
        };

        var ranking = new AlgoritmoTendenciaGenero().Ordenar(
            [(jogoGeneroPopular, 1.0), (jogoAquecido, 1.0)],
            contexto
        );

        Assert.Equal("Corrida Do Momento", ranking[0].Jogo.Nome);
    }

    [Fact]
    public void PesoInteracao_FavoritoZeradoPositivo_AbandonoNegativo_NotaCentradaNaMediaDoUsuario()
    {
        var favoritoZerado = new InteracaoUsuarioJogoRespostDto
        {
            IdUsuario = 1,
            IdJogo = 1,
            Favorito = true,
            Status = StatusJornada.Zerado,
            Nota = 5.0,
        };
        var abandonado = new InteracaoUsuarioJogoRespostDto
        {
            IdUsuario = 1,
            IdJogo = 2,
            Status = StatusJornada.Abandonado,
            Nota = 1.5,
        };
        var nota4 = new InteracaoUsuarioJogoRespostDto
        {
            IdUsuario = 1,
            IdJogo = 3,
            Nota = 4.0,
        };

        Assert.True(PesoInteracaoUtil.Calcular(favoritoZerado, 3.5) > 5.0);
        Assert.True(PesoInteracaoUtil.Calcular(abandonado, 3.5) < 0);

        // Nota 4 de quem costuma dar 3 vale mais que nota 4 de quem dá 5 pra tudo.
        Assert.True(
            PesoInteracaoUtil.Calcular(nota4, 3.0) > PesoInteracaoUtil.Calcular(nota4, 4.8)
        );
    }
}
