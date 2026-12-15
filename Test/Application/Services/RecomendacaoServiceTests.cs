using Application.Factories;
using Application.Services;
using Application.Strategies.Algoritmos;
using Domain.Dtos.Catalogo;
using Domain.Dtos.Catalogo.Commands;
using Domain.Dtos.Catalogo.Respost;
using Domain.Dtos.Loggers.Commands;
using Domain.Dtos.Loggers.Respost;
using Domain.Dtos.Posts.Commands;
using Domain.Dtos.Posts.Respost;
using Domain.Dtos.Recomendacao.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;

namespace Test.Application.Services;

public class RecomendacaoServiceTests
{
    private sealed class FakeRecomendacaoRepo : IRecomendacaoRepository
    {
        public List<InteracaoUsuarioJogoRespostDto> Interacoes { get; } = [];
        public List<EventoEngajamentoJogoRespostDto> Eventos { get; } = [];
        public Dictionary<int, List<int>> Seguindo { get; } = [];
        public Dictionary<int, string> Nomes { get; } = [];

        public Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ListarInteracoesAsync(
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<InteracaoUsuarioJogoRespostDto>>(Interacoes.ToList());

        public Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ListarInteracoesUsuarioAsync(
            int idUsuario,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyList<InteracaoUsuarioJogoRespostDto>>(
                Interacoes.Where(i => i.IdUsuario == idUsuario).ToList()
            );

        public Task<IReadOnlyList<EventoEngajamentoJogoRespostDto>> ListarEventosRecentesAsync(
            DateTime desdeUtc,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyList<EventoEngajamentoJogoRespostDto>>(
                Eventos.Where(e => e.DataEvento >= desdeUtc).ToList()
            );

        public Task<IReadOnlyList<int>> ListarIdsSeguindoAsync(
            int idUsuario,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyList<int>>(
                Seguindo.TryGetValue(idUsuario, out var ids) ? ids : []
            );

        public Task<IReadOnlyList<UsuarioResumoRecomendacaoRespostDto>> ObterUsuariosPorIdsAsync(
            IEnumerable<int> idsUsuarios,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyList<UsuarioResumoRecomendacaoRespostDto>>(
                idsUsuarios
                    .Distinct()
                    .Select(id => new UsuarioResumoRecomendacaoRespostDto
                    {
                        IdUsuario = id,
                        CodigoPublico = $"COD{id}",
                        Nome = Nomes.GetValueOrDefault(id, $"Jogador {id}"),
                    })
                    .ToList()
            );
    }

    private sealed class FakeCatalogoRepo : ICatalogoRepository
    {
        public List<JogoCatalogoRespostDto> Jogos { get; } = [];

        public Task<JogoCatalogoRespostDto?> ObterPorIdAsync(
            int idJogo,
            CancellationToken ct = default
        ) => Task.FromResult(Jogos.FirstOrDefault(j => j.IdJogo == idJogo));

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ObterPorIdsAsync(
            IEnumerable<int> idsJogos,
            CancellationToken ct = default
        )
        {
            var ids = idsJogos.ToHashSet();
            return Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>(
                Jogos.Where(j => ids.Contains(j.IdJogo)).ToList()
            );
        }

        public Task<JogoCatalogoRespostDto?> ObterPorSteamAppIdAsync(
            int steamAppId,
            CancellationToken ct = default
        ) => Task.FromResult(Jogos.FirstOrDefault(j => j.SteamAppId == steamAppId));

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ObterPorSteamAppIdsAsync(
            IEnumerable<int> steamAppIds,
            CancellationToken ct = default
        )
        {
            var ids = steamAppIds.ToHashSet();
            return Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>(
                Jogos.Where(j => ids.Contains(j.SteamAppId)).ToList()
            );
        }

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> BuscarCandidatosLocaisAsync(
            BuscarCandidatosLocaisCommandDto command,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>([]);

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ListarCatalogoLocalAsync(
            int limite = 60,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>(Jogos.Take(limite).ToList());

        public Task<JogoCatalogoRespostDto> SalvarOuAtualizarAsync(
            DetalhesJogoSteamDto detalhesSteam,
            CancellationToken ct = default
        ) => throw new NotSupportedException();
    }

    private sealed class FakeLoggerRepo : IEngajamentoLoggerRepository
    {
        public Task<IReadOnlyList<GeneroLoggerRespostDto>> ObterGeneroLoggersAsync(
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<GeneroLoggerRespostDto>>([]);

        public Task<JogoLoggerRespostDto?> ObterJogoLoggerAsync(
            int idJogo,
            CancellationToken ct = default
        ) => Task.FromResult<JogoLoggerRespostDto?>(null);

        public Task<IReadOnlyDictionary<int, JogoLoggerRespostDto>> ObterJogoLoggersPorJogosAsync(
            IEnumerable<int> idsJogos,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyDictionary<int, JogoLoggerRespostDto>>(
                new Dictionary<int, JogoLoggerRespostDto>()
            );

        public Task AplicarImpactoEstanteAsync(
            ImpactoEngajamentoEstanteCommandDto command,
            CancellationToken ct = default
        ) => Task.CompletedTask;

        public Task SincronizarAvaliacoesJogoEUsuarioAsync(
            int idJogo,
            int idUsuario,
            IReadOnlyList<Generos> generosJogo,
            int deltaPostsGenero = 0,
            CancellationToken ct = default
        ) => Task.CompletedTask;

        public Task<IReadOnlyList<UsuarioPopularComunidadeDto>> ObterUsuariosPopularesAsync(
            int limite = 10,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<UsuarioPopularComunidadeDto>>([]);
    }

    private sealed class FakeCache : ICatalogoCacheService
    {
        public Task<T?> ObterAsync<T>(string chave, CancellationToken ct = default) =>
            Task.FromResult<T?>(default);

        public Task SalvarAsync<T>(
            string chave,
            T valor,
            TimeSpan expiracao,
            CancellationToken ct = default
        ) => Task.CompletedTask;

        public Task RemoverAsync(string chave, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class FakePostRepo : IPostRepository
    {
        public List<PostDetalheRespostDto> Posts { get; } = [];

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarRecentesAsync(
            int limite = 20,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyList<PostDetalheRespostDto>>(
                Posts.OrderByDescending(p => p.DataCriacao).Take(limite).ToList()
            );

        public Task<PostDetalheRespostDto?> ObterPorIdAsync(
            int idPost,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarPorJogoAsync(
            int idJogo,
            string? ordenacao = null,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarPorUsuarioAsync(
            int idUsuario,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<(
            PostDetalheRespostDto Post,
            bool FoiCriadoNovo
        )> SalvarOuAtualizarDoUsuarioNoJogoAsync(
            SalvarPostCommandDto command,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<bool> ExcluirAsync(
            int idPost,
            int idUsuarioSolicitante,
            bool podeModerar = false,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<bool> RemoverComentarioAsync(
            int idComentario,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<ResultadoCurtidaRespostDto> AlternarCurtidaPostAsync(
            int idPost,
            int idUsuario,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<ComentarioRespostDto>> ListarComentariosPorPostAsync(
            int idPost,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<ComentarioRespostDto> AdicionarComentarioAsync(
            CriarComentarioCommandDto command,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<ResultadoCurtidaRespostDto> AlternarCurtidaComentarioAsync(
            int idComentario,
            int idUsuario,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<
            IReadOnlyList<FaixaDistribuicaoFogueirasDto>
        > ObterDistribuicaoFogueirasJogoAsync(int idJogo, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class SteamIndisponivel : ISteamStoreService
    {
        public Task<IReadOnlyList<ItemBuscaSteamDto>> BuscarJogosAsync(
            string jogoBuscado,
            CancellationToken ct = default
        ) => throw new IntegrationException("offline");

        public Task<DestaquesSteamDto> ObterDestaquesAsync(CancellationToken ct = default) =>
            throw new IntegrationException("offline");

        public Task<DetalhesJogoSteamDto?> ObterDetalhesJogoAsync(
            int steamAppId,
            CancellationToken ct = default
        ) => throw new IntegrationException("offline");
    }

    private static JogoCatalogoRespostDto Jogo(int id, string nome, params Generos[] generos) =>
        new()
        {
            IdJogo = id,
            SteamAppId = id * 100,
            Nome = nome,
            Descricao = $"Sinopse de {nome}",
            Imagem = $"https://img/{id}.jpg",
            Desenvolvedora = "Estúdio",
            Publicadora = "Editora",
            Generos = generos,
            NotaMetacritic = 80,
        };

    private static InteracaoUsuarioJogoRespostDto Curtiu(
        int idUsuario,
        int idJogo,
        bool favorito = false
    ) =>
        new()
        {
            IdUsuario = idUsuario,
            IdJogo = idJogo,
            Jogado = true,
            Status = StatusJornada.Zerado,
            Nota = 4.5,
            Favorito = favorito,
            DataAtualizacao = DateTime.UtcNow,
        };

    private static (
        RecomendacaoService Service,
        FakeRecomendacaoRepo Repo,
        FakeCatalogoRepo Catalogo
    ) Criar()
    {
        var repo = new FakeRecomendacaoRepo();
        var catalogo = new FakeCatalogoRepo();
        catalogo.Jogos.AddRange([
            Jogo(1, "Hollow Knight", Generos.Indie, Generos.Acao),
            Jogo(2, "Celeste", Generos.Indie),
            Jogo(3, "Dead Cells", Generos.Indie, Generos.Acao),
            Jogo(4, "Forza Horizon", Generos.Corrida),
            Jogo(5, "Hades", Generos.Indie, Generos.Acao),
        ]);

        var service = new RecomendacaoService(
            repo,
            catalogo,
            new FakeLoggerRepo(),
            new FakeCache()
        );
        return (service, repo, catalogo);
    }

    [Fact]
    public async Task ObterParaVoce_QuemTemOsMesmosJogosRecomenda_ComMotivoDoJogoQueOriginouASugestao()
    {
        var (service, repo, _) = Criar();
        repo.Interacoes.AddRange([
            Curtiu(1, 1),
            Curtiu(1, 2),
            Curtiu(2, 1),
            Curtiu(2, 2),
            Curtiu(3, 4),
            Curtiu(9, 1, favorito: true),
        ]);

        var resposta = await service.ObterParaVoceAsync(9, limite: 3);

        Assert.Equal("Celeste", resposta.Itens[0].Nome);
        Assert.Equal("Porque você curtiu Hollow Knight", resposta.Itens[0].MotivoRecomendacao);
        Assert.Contains(resposta.Origem, new[] { "colaborativo", "hibrido" });
        Assert.DoesNotContain(resposta.Itens, i => i.Nome == "Hollow Knight");
    }

    [Fact]
    public async Task ObterParaVoce_SemVizinhos_UsaAfinidadeDeGeneros_ESemHistoricoRetornaVazio()
    {
        var (service, repo, _) = Criar();
        repo.Interacoes.Add(Curtiu(9, 1, favorito: true));

        var porConteudo = await service.ObterParaVoceAsync(9, limite: 3);
        var semHistorico = await service.ObterParaVoceAsync(42, limite: 3);

        Assert.Equal("conteudo", porConteudo.Origem);
        Assert.DoesNotContain(porConteudo.Itens, i => i.Nome == "Forza Horizon");
        Assert.All(porConteudo.Itens, i =>
            Assert.StartsWith("Porque você curte", i.MotivoRecomendacao)
        );
        Assert.Equal("sem-historico", semHistorico.Origem);
        Assert.Empty(semHistorico.Itens);
    }

    [Fact]
    public async Task ObterJogosSimilares_RetornaQuemJogouTambemJogou_EVazioParaJogoDesconhecido()
    {
        var (service, repo, _) = Criar();
        repo.Interacoes.AddRange([
            Curtiu(1, 1),
            Curtiu(1, 3),
            Curtiu(2, 1),
            Curtiu(2, 3),
            Curtiu(3, 1),
            Curtiu(3, 5),
        ]);

        var similares = await service.ObterJogosSimilaresAsync(100, limite: 5);
        var desconhecido = await service.ObterJogosSimilaresAsync(999999, limite: 5);

        Assert.Equal("Dead Cells", similares.Itens[0].Nome);
        Assert.Equal(
            "2 jogadores de Hollow Knight também curtiram",
            similares.Itens[0].MotivoRecomendacao
        );
        Assert.Empty(desconhecido.Itens);
    }

    [Fact]
    public async Task JogadoresCompativeis_IgnoraQuemJaSegue_ECompatibilidadeComigoMesmoEhInvalida()
    {
        var (service, repo, _) = Criar();
        repo.Interacoes.AddRange([
            Curtiu(9, 1),
            Curtiu(9, 2),
            Curtiu(9, 3),
            Curtiu(1, 1),
            Curtiu(1, 2),
            Curtiu(1, 3),
            Curtiu(2, 1),
            Curtiu(2, 2),
            Curtiu(2, 3),
        ]);
        repo.Seguindo[9] = [2];
        repo.Nomes[1] = "Ana";

        var compativeis = await service.ObterJogadoresCompativeisAsync(9, limite: 5);
        var compatibilidade = await service.ObterCompatibilidadeAsync(9, 1);

        var unico = Assert.Single(compativeis);
        Assert.Equal("Ana", unico.NomeUsuario);
        Assert.Equal(3, unico.TotalJogosEmComum);
        Assert.Equal(3, unico.JogosEmComum.Count);
        Assert.Equal(compatibilidade.Compatibilidade, unico.Compatibilidade);
        Assert.True(compatibilidade.Compatibilidade >= 60);
        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ObterCompatibilidadeAsync(9, 9)
        );
    }

    [Fact]
    public async Task VitrineHome_UsuarioLogado_RecebeSecaoParaVoce_EFeedPriorizaQuemEleSegue()
    {
        var (recomendacaoService, repo, catalogo) = Criar();
        for (var i = 6; i <= 12; i++)
        {
            catalogo.Jogos.Add(Jogo(i, $"Indie {i}", Generos.Indie));
        }

        repo.Interacoes.Add(Curtiu(9, 1, favorito: true));
        repo.Seguindo[9] = [7];

        var agora = DateTime.UtcNow;
        var posts = new FakePostRepo();
        posts.Posts.Add(NovoPost(1, idUsuario: 5, agora.AddMinutes(-5)));
        posts.Posts.Add(NovoPost(2, idUsuario: 7, agora.AddHours(-3)));

        var vitrine = new VitrineService(
            catalogo,
            posts,
            new FakeLoggerRepo(),
            new SteamIndisponivel(),
            new FakeCache(),
            new AlgoritmoCuradoriaFactory([
                new AlgoritmoPopularidadeJogo(),
                new AlgoritmoTendenciaGenero(),
                new AlgoritmoCustoBeneficio(),
            ]),
            repo,
            recomendacaoService
        );

        var logado = await vitrine.ObterVitrineHomeAsync(idUsuarioAtual: 9);
        var anonimo = await vitrine.ObterVitrineHomeAsync();

        var paraVoce = logado.Secoes.Single(s => s.Id == "para-voce");
        Assert.All(paraVoce.Jogos, j =>
            Assert.False(string.IsNullOrWhiteSpace(j.MotivoRecomendacao))
        );
        Assert.DoesNotContain(anonimo.Secoes, s => s.Id == "para-voce");

        var feedLogado = logado.Secoes.Single(s => s.Tipo == "REVIEWS").Reviews;
        var feedAnonimo = anonimo.Secoes.Single(s => s.Tipo == "REVIEWS").Reviews;
        Assert.Equal(7, feedLogado[0].IdUsuario);
        Assert.Equal(5, feedAnonimo[0].IdUsuario);
    }

    private static PostDetalheRespostDto NovoPost(int idPost, int idUsuario, DateTime data) =>
        new()
        {
            IdPost = idPost,
            IdUsuario = idUsuario,
            NomeAutor = $"Autor {idUsuario}",
            IdJogo = 1,
            SteamAppId = 100,
            NomeJogo = "Hollow Knight",
            ImagemJogo = "https://img/1.jpg",
            DesenvolvedoraJogo = "Team Cherry",
            Titulo = "Review",
            Fogueiras = 4.5,
            Conteudo = "Muito bom",
            DataCriacao = data,
        };
}
