using Application.Dtos.Estantes.Requests;
using Application.Dtos.Estantes.Responses;
using Application.Dtos.Moderacao.Requests;
using Application.Dtos.Notificacoes.Responses;
using Application.Dtos.Posts.Requests;
using Application.Interfaces;
using Application.Services;
using Domain.Dtos.Catalogo;
using Domain.Dtos.Catalogo.Commands;
using Domain.Dtos.Catalogo.Respost;
using Domain.Dtos.Diario.Commands;
using Domain.Dtos.Diario.Respost;
using Domain.Dtos.Loggers.Commands;
using Domain.Dtos.Loggers.Respost;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Dtos.Notificacoes.Respost;
using Domain.Dtos.Posts.Commands;
using Domain.Dtos.Posts.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;
using Domain.Model;
using Xunit;

namespace Test.Application.Services;

public class NotificacaoServiceTests
{
    private sealed class FakeNotificacaoRepository : INotificacaoRepository
    {
        private int _proximoId = 1;
        public List<NotificacaoRespostDto> Armazenadas { get; } = [];
        public Dictionary<int, string> NomesUsuarios { get; } =
            new()
            {
                [1] = "Admin Checkpoint",
                [2] = "Bruno Diniz",
                [10] = "Lucas Pereira",
                [15] = "Lucas Pereira",
            };
        public List<int> IdsModeradoresEAdmins { get; } = [1, 2];

        public Task<NotificacaoRespostDto> CriarAsync(
            CriarNotificacaoCommandDto command,
            CancellationToken cancellationToken = default
        )
        {
            var criada = new NotificacaoRespostDto
            {
                IdNotificacao = _proximoId++,
                IdUsuarioDestino = command.IdUsuarioDestino,
                IdUsuarioOrigem = command.IdUsuarioOrigem,
                NomeUsuarioOrigem =
                    command.IdUsuarioOrigem.HasValue
                    && NomesUsuarios.TryGetValue(command.IdUsuarioOrigem.Value, out var nome)
                        ? nome
                        : null,
                Tipo = command.Tipo,
                Titulo = command.Titulo.Trim(),
                Mensagem = command.Mensagem.Trim(),
                LinkDestino = command.LinkDestino,
                IdReferencia = command.IdReferencia,
                Lida = false,
                DataCriacao = DateTime.UtcNow,
            };

            Armazenadas.Add(criada);
            return Task.FromResult(criada);
        }

        public async Task CriarEmLoteAsync(
            IEnumerable<CriarNotificacaoCommandDto> commands,
            CancellationToken cancellationToken = default
        )
        {
            foreach (var cmd in commands)
            {
                await CriarAsync(cmd, cancellationToken);
            }
        }

        public Task<IReadOnlyList<NotificacaoRespostDto>> ListarPorUsuarioAsync(
            int idUsuario,
            bool apenasNaoLidas = false,
            int limite = 30,
            CancellationToken cancellationToken = default
        )
        {
            IEnumerable<NotificacaoRespostDto> query = Armazenadas.Where(n =>
                n.IdUsuarioDestino == idUsuario
            );

            if (apenasNaoLidas)
            {
                query = query.Where(n => !n.Lida);
            }

            IReadOnlyList<NotificacaoRespostDto> resultado = query
                .OrderByDescending(n => n.IdNotificacao)
                .Take(limite)
                .ToList();

            return Task.FromResult(resultado);
        }

        public Task<int> ContarNaoLidasAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(Armazenadas.Count(n => n.IdUsuarioDestino == idUsuario && !n.Lida));

        public Task<NotificacaoRespostDto?> MarcarComoLidaAsync(
            int idNotificacao,
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            var indice = Armazenadas.FindIndex(n =>
                n.IdNotificacao == idNotificacao && n.IdUsuarioDestino == idUsuario
            );
            if (indice < 0)
            {
                return Task.FromResult<NotificacaoRespostDto?>(null);
            }

            var atualizada = Armazenadas[indice] with
            {
                Lida = true,
                DataLeitura = DateTime.UtcNow,
            };
            Armazenadas[indice] = atualizada;
            return Task.FromResult<NotificacaoRespostDto?>(atualizada);
        }

        public Task<int> MarcarTodasComoLidasAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            var marcadas = 0;
            for (var i = 0; i < Armazenadas.Count; i++)
            {
                if (Armazenadas[i].IdUsuarioDestino == idUsuario && !Armazenadas[i].Lida)
                {
                    Armazenadas[i] = Armazenadas[i] with
                    {
                        Lida = true,
                        DataLeitura = DateTime.UtcNow,
                    };
                    marcadas++;
                }
            }

            return Task.FromResult(marcadas);
        }

        public Task<bool> ExcluirAsync(
            int idNotificacao,
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            var removidos = Armazenadas.RemoveAll(n =>
                n.IdNotificacao == idNotificacao && n.IdUsuarioDestino == idUsuario
            );
            return Task.FromResult(removidos > 0);
        }

        public Task<IReadOnlyList<int>> ListarIdsModeradoresEAdminsAtivosAsync(
            int? excluirUsuarioId = null,
            CancellationToken cancellationToken = default
        )
        {
            IReadOnlyList<int> resultado = IdsModeradoresEAdmins
                .Where(id => !excluirUsuarioId.HasValue || id != excluirUsuarioId.Value)
                .ToList();
            return Task.FromResult(resultado);
        }

        public Task<string?> ObterNomeUsuarioAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(NomesUsuarios.TryGetValue(idUsuario, out var nome) ? nome : null);
    }

    private sealed class FakeEstanteService(
        PromocoesPretendeJogarResponseDto? promocoes = null,
        bool lancarErro = false
    ) : IEstanteService
    {
        public Task<EstantesUsuarioResponseDto> ObterEstantesUsuarioAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<EstantesUsuarioResponseDto> AdicionarJogoAsync(
            int idUsuario,
            AlterarJogoEstanteRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<EstantesUsuarioResponseDto> RemoverJogoAsync(
            int idUsuario,
            AlterarJogoEstanteRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<EstanteFavoritosResponseDto> AtualizarConfiguracaoFavoritosAsync(
            int idUsuario,
            AtualizarFavoritosConfigRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<EstantePretendeJogarResponseDto> AtualizarConfiguracaoPretendeJogarAsync(
            int idUsuario,
            AtualizarPretendeJogarConfigRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<PromocoesPretendeJogarResponseDto> ObterPromocoesPretendeJogarAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            if (lancarErro)
            {
                throw new HttpRequestException("Steam offline");
            }

            return Task.FromResult(
                promocoes
                    ?? new PromocoesPretendeJogarResponseDto
                    {
                        NotificacoesAtivas = false,
                        TotalEmPromocao = 0,
                        JogosEmPromocao = [],
                    }
            );
        }
    }

    private sealed class FakePostRepository : IPostRepository
    {
        public bool ProximaCurtidaAtiva { get; set; } = true;

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarRecentesAsync(
            int limite = 20,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<PostDetalheRespostDto>>([]);

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarPorJogoAsync(
            int idJogo,
            string? ordenacao = null,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<PostDetalheRespostDto>>([]);

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarPorUsuarioAsync(
            int idUsuario,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<PostDetalheRespostDto>>([]);

        public Task<PostDetalheRespostDto?> ObterPorIdAsync(
            int idPost,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<PostDetalheRespostDto?>(
                new PostDetalheRespostDto
                {
                    IdPost = idPost,
                    IdUsuario = 10,
                    NomeAutor = "Lucas Pereira",
                    IdJogo = 1,
                    SteamAppId = 620,
                    NomeJogo = "Portal 2",
                    ImagemJogo = string.Empty,
                    DesenvolvedoraJogo = "Valve",
                    Titulo = "Obra-prima",
                    Fogueiras = 5,
                    Conteudo = "Incrível",
                    QuantidadeCurtidas = 1,
                    QuantidadeComentarios = 1,
                    TemSpoiler = false,
                    CurtidoPeloUsuarioAtual = false,
                    DoUsuarioAtual = false,
                    Tags = [],
                    DataCriacao = DateTime.UtcNow,
                }
            );

        public Task<(
            PostDetalheRespostDto Post,
            bool FoiCriadoNovo
        )> SalvarOuAtualizarDoUsuarioNoJogoAsync(
            SalvarPostCommandDto command,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<bool> RemoverComentarioAsync(
            int idComentario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(false);

        public Task<bool> ExcluirAsync(
            int idPost,
            int idUsuarioSolicitante,
            bool podeModerar = false,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<ResultadoCurtidaRespostDto> AlternarCurtidaPostAsync(
            int idPost,
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            var resultado = new ResultadoCurtidaRespostDto
            {
                IdAlvo = idPost,
                Curtido = ProximaCurtidaAtiva,
                QuantidadeCurtidas = ProximaCurtidaAtiva ? 1 : 0,
                IdUsuarioAutorAlvo = 10,
                IdPostRelacionado = idPost,
                TituloAlvo = "Obra-prima",
            };
            return Task.FromResult(resultado);
        }

        public Task<IReadOnlyList<ComentarioRespostDto>> ListarComentariosPorPostAsync(
            int idPost,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<ComentarioRespostDto>>([]);

        public Task<ComentarioRespostDto> AdicionarComentarioAsync(
            CriarComentarioCommandDto command,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new ComentarioRespostDto
                {
                    IdComentario = 88,
                    IdPost = command.IdPost,
                    IdUsuario = command.IdUsuario,
                    NomeAutor = "Bruno Diniz",
                    Conteudo = command.Conteudo,
                    QuantidadeCurtidas = 0,
                    TemSpoiler = command.TemSpoiler,
                    CurtidoPeloUsuarioAtual = false,
                    DoUsuarioAtual = true,
                    DataCriacao = DateTime.UtcNow,
                }
            );

        public Task<ResultadoCurtidaRespostDto> AlternarCurtidaComentarioAsync(
            int idComentario,
            int idUsuario,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new ResultadoCurtidaRespostDto
                {
                    IdAlvo = idComentario,
                    Curtido = true,
                    QuantidadeCurtidas = 1,
                    IdUsuarioAutorAlvo = 10,
                    IdPostRelacionado = 42,
                    TituloAlvo = "Excelente análise!",
                }
            );

        public Task<
            IReadOnlyList<FaixaDistribuicaoFogueirasDto>
        > ObterDistribuicaoFogueirasJogoAsync(
            int idJogo,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<FaixaDistribuicaoFogueirasDto>>([]);
    }

    private sealed class FakeSolicitacaoRepository : ISolicitacaoModeradorRepository
    {
        public Dictionary<int, Usuario> Usuarios { get; } = [];
        public SolicitacaoModerador? Solicitacao { get; set; }

        public Task<SolicitacaoModerador> CriarAsync(SolicitacaoModerador solicitacao)
        {
            solicitacao.Id = 50;
            Solicitacao = solicitacao;
            return Task.FromResult(solicitacao);
        }

        public Task<SolicitacaoModerador?> ObterPorIdAsync(int id) =>
            Task.FromResult(Solicitacao?.Id == id ? Solicitacao : null);

        public Task<SolicitacaoModerador?> ObterUltimaPorUsuarioAsync(int idUsuarioSolicitante) =>
            Task.FromResult(
                Solicitacao?.IdUsuarioSolicitante == idUsuarioSolicitante ? Solicitacao : null
            );

        public Task<bool> ExisteSolicitacaoAbertaAsync(int idUsuarioSolicitante) =>
            Task.FromResult(false);

        public Task<IReadOnlyList<SolicitacaoModerador>> ListarAsync(
            StatusSolicitacaoModerador? status = null
        ) => Task.FromResult<IReadOnlyList<SolicitacaoModerador>>([]);

        public Task<Usuario?> ObterUsuarioPorIdAsync(int idUsuario) =>
            Task.FromResult(Usuarios.TryGetValue(idUsuario, out var u) ? u : null);

        public Task<Post?> ObterPostPorIdAsync(int idPost) => Task.FromResult<Post?>(null);

        public Task SalvarAlteracoesAsync() => Task.CompletedTask;
    }

    private sealed class DummyDiarioRepository : IDiarioRepository
    {
        public Task<IReadOnlyList<RegistroDiarioRespostDto>> ListarPorUsuarioAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<RegistroDiarioRespostDto?> ObterPorUsuarioEJogoAsync(
            int idUsuario,
            int idJogo,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<NotaOrfaRespostDto>> ListarNotasOrfasAsync(
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<NotaOrfaRespostDto>>([]);

        public Task RemoverNotaAsync(
            int idUsuario,
            int idJogo,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;

        public Task<RegistroDiarioRespostDto> SalvarOuAtualizarAsync(
            SalvarAvaliacaoDiarioCommandDto command,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<RegistroDiarioRespostDto> AlternarJogadoAsync(
            int idUsuario,
            int idJogo,
            bool jogado,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();
    }

    private sealed class DummyCatalogoRepository : ICatalogoRepository
    {
        public Task<JogoCatalogoRespostDto?> ObterPorIdAsync(
            int idJogo,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ObterPorIdsAsync(
            IEnumerable<int> idsJogos,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<JogoCatalogoRespostDto?> ObterPorSteamAppIdAsync(
            int steamAppId,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ObterPorSteamAppIdsAsync(
            IEnumerable<int> steamAppIds,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> BuscarCandidatosLocaisAsync(
            BuscarCandidatosLocaisCommandDto command,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ListarCatalogoLocalAsync(
            int limite = 60,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<JogoCatalogoRespostDto> SalvarOuAtualizarAsync(
            DetalhesJogoSteamDto detalhesSteam,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();
    }

    private sealed class DummyLoggerRepository : IEngajamentoLoggerRepository
    {
        public Task<IReadOnlyList<GeneroLoggerRespostDto>> ObterGeneroLoggersAsync(
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<JogoLoggerRespostDto?> ObterJogoLoggerAsync(
            int idJogo,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyDictionary<int, JogoLoggerRespostDto>> ObterJogoLoggersPorJogosAsync(
            IEnumerable<int> idsJogos,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task AplicarImpactoEstanteAsync(
            ImpactoEngajamentoEstanteCommandDto command,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task SincronizarAvaliacoesJogoEUsuarioAsync(
            int idJogo,
            int idUsuario,
            IReadOnlyList<Generos> generosJogo,
            int deltaPostsGenero = 0,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<UsuarioPopularComunidadeDto>> ObterUsuariosPopularesAsync(
            int limite = 10,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();
    }

    private sealed class DummySteamService : ISteamStoreService
    {
        public Task<IReadOnlyList<ItemBuscaSteamDto>> BuscarJogosAsync(
            string jogoBuscado,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<DestaquesSteamDto> ObterDestaquesAsync(
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<DetalhesJogoSteamDto?> ObterDetalhesJogoAsync(
            int steamAppId,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();
    }

    private sealed class DummyCacheService : ICatalogoCacheService
    {
        public Task<T?> ObterAsync<T>(
            string chave,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task SalvarAsync<T>(
            string chave,
            T valor,
            TimeSpan ttl,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task RemoverAsync(string chave, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    [Fact]
    public async Task ObterMinhasNotificacoesAsync_RetornaNotificacoesSociaisEContagemComPromocoes()
    {
        var repo = new FakeNotificacaoRepository();
        var estante = new FakeEstanteService(
            new PromocoesPretendeJogarResponseDto
            {
                NotificacoesAtivas = true,
                TotalEmPromocao = 1,
                JogosEmPromocao =
                [
                    new PromocaoJogoEstanteResponseDto
                    {
                        IdJogo = 1,
                        SteamAppId = 1145360,
                        Nome = "Hades",
                        Imagem = "https://steam/hades.jpg",
                        PrecoOriginalCentavos = 7399,
                        PrecoFinalCentavos = 2959,
                        PercentualDesconto = 60,
                        ConsultadoEm = DateTime.UtcNow,
                    },
                ],
            }
        );

        var service = new NotificacaoService(repo, estante);
        await service.NotificarCurtidaPostAsync(10, 2, 42, "Hades");

        var resultado = await service.ObterMinhasNotificacoesAsync(10);

        Assert.Equal(1, resultado.TotalNaoLidas);
        Assert.True(resultado.NotificacoesPromocaoAtivas);
        Assert.Single(resultado.Itens);
        Assert.Equal("CurtidaPost", resultado.Itens[0].Tipo);
        Assert.Equal("/review/42", resultado.Itens[0].LinkDestino);
        Assert.Single(resultado.Promocoes);
        Assert.Equal(60, resultado.Promocoes[0].PercentualDesconto);
    }

    [Fact]
    public async Task ObterMinhasNotificacoesAsync_FalhaNaSteamNaoQuebraNotificacoesSociais()
    {
        var repo = new FakeNotificacaoRepository();
        var estante = new FakeEstanteService(lancarErro: true);
        var service = new NotificacaoService(repo, estante);

        await service.NotificarCurtidaPostAsync(10, 2, 42, "Portal 2");
        var resultado = await service.ObterMinhasNotificacoesAsync(10);

        Assert.Equal(1, resultado.TotalNaoLidas);
        Assert.Single(resultado.Itens);
        Assert.Empty(resultado.Promocoes);
    }

    [Fact]
    public async Task NotificarCurtidaPostAsync_IgnoraAutoCurtidaDoProprioAutor()
    {
        var repo = new FakeNotificacaoRepository();
        var service = new NotificacaoService(repo);

        await service.NotificarCurtidaPostAsync(10, 10, 55, "Portal 2");

        Assert.Empty(repo.Armazenadas);
    }

    [Fact]
    public async Task MarcarComoLidaEMarcarTodasEExcluir_FuncionamEValidamPropriedade()
    {
        var repo = new FakeNotificacaoRepository();
        var service = new NotificacaoService(repo);

        await service.NotificarCurtidaPostAsync(10, 2, 42, "Portal 2");
        await service.NotificarComentarioPostAsync(
            10,
            2,
            42,
            "Bruno Diniz",
            "Portal 2",
            "Excelente!"
        );

        var primeira = await service.MarcarComoLidaAsync(1, 10);
        Assert.True(primeira.Lida);
        Assert.Equal(1, (await service.ContarNaoLidasAsync(10)).TotalNaoLidas);

        await Assert.ThrowsAsync<NotFoundException>(() => service.MarcarComoLidaAsync(1, 999));

        var todas = await service.MarcarTodasComoLidasAsync(10);
        Assert.Equal(1, todas.QuantidadeMarcadas);
        Assert.Equal(0, (await service.ContarNaoLidasAsync(10)).TotalNaoLidas);

        await service.ExcluirAsync(1, 10);
        Assert.Single(repo.Armazenadas);
        await Assert.ThrowsAsync<NotFoundException>(() => service.ExcluirAsync(1, 10));
    }

    [Fact]
    public async Task PostService_DisparaNotificacoesParaCurtidaEComentarioENaoParaDescurtida()
    {
        var notifRepo = new FakeNotificacaoRepository();
        var notifService = new NotificacaoService(notifRepo);
        var postRepo = new FakePostRepository();

        var postService = new PostService(
            postRepo,
            new DummyDiarioRepository(),
            new DummyCatalogoRepository(),
            new DummyLoggerRepository(),
            new DummySteamService(),
            new DummyCacheService(),
            notifService
        );

        postRepo.ProximaCurtidaAtiva = true;
        await postService.AlternarCurtidaPostAsync(42, 2);

        postRepo.ProximaCurtidaAtiva = false;
        await postService.AlternarCurtidaPostAsync(42, 2);

        await postService.AdicionarComentarioAsync(
            42,
            2,
            new CriarComentarioRequestDto { Texto = "Concordo demais com sua análise!" }
        );

        await postService.AlternarCurtidaComentarioAsync(88, 2);

        Assert.Equal(3, notifRepo.Armazenadas.Count);
        Assert.Contains(notifRepo.Armazenadas, n => n.Tipo == TipoNotificacao.CurtidaPost);
        Assert.Contains(notifRepo.Armazenadas, n => n.Tipo == TipoNotificacao.ComentarioPost);
        Assert.Contains(notifRepo.Armazenadas, n => n.Tipo == TipoNotificacao.CurtidaComentario);
    }

    [Fact]
    public async Task SolicitacaoModeradorService_CriarEAprovar_NotificaModeradoresESolicitante()
    {
        var notifRepo = new FakeNotificacaoRepository();
        var notifService = new NotificacaoService(notifRepo);
        var modRepo = new FakeSolicitacaoRepository();

        modRepo.Usuarios[15] = new Usuario
        {
            Id = 15,
            Nome = "Lucas Pereira",
            Email = "lucas@checkpoint.gg",
            Senha = "hash",
            TipoPerfil = TipoPerfilUsuario.Regular,
        };
        modRepo.Usuarios[1] = new Usuario
        {
            Id = 1,
            Nome = "Admin Checkpoint",
            Email = "admin@checkpoint.gg",
            Senha = "hash",
            TipoPerfil = TipoPerfilUsuario.Admin,
        };

        var modService = new SolicitacaoModeradorService(modRepo, notifService);

        await modService.SolicitarAsync(
            15,
            new CriarSolicitacaoModeradorRequestDto
            {
                Motivo = "Quero ajudar a comunidade mantendo os spoilers marcados.",
            }
        );

        await modService.AprovarAsync(50, 1);

        Assert.Equal(
            2,
            notifRepo.Armazenadas.Count(n => n.Tipo == TipoNotificacao.NovaSolicitacaoModerador)
        );
        Assert.Contains(notifRepo.Armazenadas, n =>
            n.IdUsuarioDestino == 15
            && n.Tipo == TipoNotificacao.SolicitacaoModeradorAprovada
            && n.LinkDestino == "/configuracoes"
        );
    }

    [Fact]
    public async Task NotificarNovoSeguidorAsync_DeveCriarNotificacaoComLinkParaPerfilDoSeguidor()
    {
        var repo = new FakeNotificacaoRepository();
        var service = new NotificacaoService(repo);

        await service.NotificarNovoSeguidorAsync(idUsuarioSeguido: 10, idUsuarioSeguidor: 2);
        await service.NotificarNovoSeguidorAsync(idUsuarioSeguido: 2, idUsuarioSeguidor: 2);

        var notificacao = Assert.Single(repo.Armazenadas);
        Assert.Equal(10, notificacao.IdUsuarioDestino);
        Assert.Equal(2, notificacao.IdUsuarioOrigem);
        Assert.Equal(TipoNotificacao.NovoSeguidor, notificacao.Tipo);
        Assert.Equal("Bruno Diniz começou a seguir você.", notificacao.Mensagem);
        Assert.Equal("/perfil/2", notificacao.LinkDestino);
    }
}
