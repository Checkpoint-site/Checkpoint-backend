using Application.Dtos.Moderacao.Requests;
using Application.Dtos.Posts.Requests;
using Application.Dtos.Posts.Responses;
using Application.Interfaces;
using Application.Services;
using Domain.Dtos.Conta.Respost;
using Domain.Dtos.Moderacao.Respost;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Model;

namespace Test.Application.Services;

public class ModeracaoServiceTests
{
    private sealed class Memoria
    {
        public readonly List<Usuario> Usuarios = [];
        public readonly List<Post> Posts = [];
        public readonly List<Comentario> Comentarios = [];
        public readonly List<AcaoModeracao> Acoes = [];
        public readonly List<CriarNotificacaoCommandDto> Notificacoes = [];
        public readonly HashSet<string> EmailsBanidos = new(StringComparer.OrdinalIgnoreCase);
        public readonly List<SolicitacaoModerador> Solicitacoes = [];
    }

    private sealed class FakeModeracaoRepository(Memoria mem) : IModeracaoRepository
    {
        public Task<Usuario?> ObterUsuarioAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                mem.Usuarios.FirstOrDefault(u => u.Id == idUsuario && !u.ContaDeletada)
            );

        public Task<Post?> ObterPostAsync(
            int idPost,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(mem.Posts.FirstOrDefault(p => p.IdPost == idPost));

        public Task<Comentario?> ObterComentarioAsync(
            int idComentario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(mem.Comentarios.FirstOrDefault(c => c.IdComentario == idComentario));

        public Task<SolicitacaoModerador?> ObterUltimaSolicitacaoAprovadaAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                mem.Solicitacoes.Where(s =>
                        s.IdUsuarioSolicitante == idUsuario
                        && s.Status == StatusSolicitacaoModerador.Aprovada
                    )
                    .OrderByDescending(s => s.DataCriacao)
                    .FirstOrDefault()
            );

        public Task<IReadOnlyList<int>> ListarIdsAdminsAtivosAsync(
            int? excluirUsuarioId = null,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<IReadOnlyList<int>>(
                mem.Usuarios.Where(u =>
                        u.TipoPerfil == TipoPerfilUsuario.Admin
                        && !u.ContaDeletada
                        && u.Id != excluirUsuarioId
                    )
                    .Select(u => u.Id)
                    .ToList()
            );

        public Task RegistrarAsync(
            AcaoModeracao acao,
            IReadOnlyList<CriarNotificacaoCommandDto> notificacoes,
            CancellationToken cancellationToken = default
        )
        {
            mem.Acoes.Add(acao);
            mem.Notificacoes.AddRange(notificacoes);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AcaoModeracaoRespostDto>> ListarHistoricoAsync(
            int limite,
            int? idUsuarioAlvo = null,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<IReadOnlyList<AcaoModeracaoRespostDto>>(
                mem.Acoes.Where(a => idUsuarioAlvo == null || a.IdUsuarioAlvo == idUsuarioAlvo)
                    .Take(limite)
                    .Select(a => new AcaoModeracaoRespostDto
                    {
                        Id = a.Id,
                        Tipo = a.Tipo,
                        IdModerador = a.IdModerador,
                        NomeModerador = mem.Usuarios.Single(u => u.Id == a.IdModerador).Nome,
                        Descricao = a.Descricao,
                        Motivo = a.Motivo,
                        IdUsuarioAlvo = a.IdUsuarioAlvo,
                        DataCriacao = a.DataCriacao,
                    })
                    .ToList()
            );

        public Task<IReadOnlyList<ModeradorRespostDto>> ListarModeradoresAsync(
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<IReadOnlyList<ModeradorRespostDto>>(
                mem.Usuarios.Where(u =>
                        u.TipoPerfil == TipoPerfilUsuario.Moderador && !u.ContaDeletada
                    )
                    .Select(u => new ModeradorRespostDto
                    {
                        Id = u.Id,
                        Nome = u.Nome,
                        CodigoPublico = u.CodigoPublico,
                        TotalAcoes = mem.Acoes.Count(a => a.IdModerador == u.Id),
                    })
                    .ToList()
            );
    }

    private sealed class FakePostService(Memoria mem) : IPostService
    {
        public Task RemoverPorModeracaoAsync(
            int idPost,
            CancellationToken cancellationToken = default
        )
        {
            mem.Posts.Single(p => p.IdPost == idPost).PostDeletado = true;
            return Task.CompletedTask;
        }

        public Task RemoverComentarioPorModeracaoAsync(
            int idComentario,
            CancellationToken cancellationToken = default
        )
        {
            mem.Comentarios.Single(c => c.IdComentario == idComentario).ComentarioDeletado = true;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<PostResponseDto>> ListarRecentesAsync(
            int limite = 20,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<PostComComentariosResponseDto> ObterDetalhesComComentariosAsync(
            int idPost,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<PostResponseDto>> ListarPorJogoSteamAppIdAsync(
            int steamAppId,
            string? ordenacao = null,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<PostResponseDto> SalvarPorJogoSteamAppIdAsync(
            int idUsuario,
            int steamAppId,
            SalvarPostRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task ExcluirAsync(
            int idPost,
            int idUsuarioSolicitante,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<CurtidaResponseDto> AlternarCurtidaPostAsync(
            int idPost,
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<ComentarioResponseDto>> ListarComentariosAsync(
            int idPost,
            int? idUsuarioAtual = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<ComentarioResponseDto> AdicionarComentarioAsync(
            int idPost,
            int idUsuario,
            CriarComentarioRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<CurtidaResponseDto> AlternarCurtidaComentarioAsync(
            int idComentario,
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();
    }

    private sealed class FakeContaRepository(Memoria mem) : IContaRepository
    {
        public Task MarcarContaDeletadaAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            var usuario = mem.Usuarios.Single(u => u.Id == idUsuario);
            usuario.ContaDeletada = true;
            usuario.Email = $"{idUsuario}.x@conta-excluida.invalid";
            return Task.CompletedTask;
        }

        public Task<SituacaoContaRespostDto?> ObterSituacaoAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<CredenciaisContaRespostDto?> ObterCredenciaisAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<bool> EmailEmUsoAsync(
            string email,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task AtualizarSenhaAsync(
            int idUsuario,
            string senhaHash,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<bool> AtualizarEmailAsync(
            int idUsuario,
            string novoEmail,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();
    }

    private sealed class FakeEmailBanidoRepository(Memoria mem) : IEmailBanidoRepository
    {
        public Task<bool> EstaBanidoAsync(
            string email,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(mem.EmailsBanidos.Contains(email));

        public Task BanirAsync(
            string email,
            int? idUsuarioBanido,
            int idAdmin,
            string motivo,
            CancellationToken cancellationToken = default
        )
        {
            mem.EmailsBanidos.Add(email);
            return Task.CompletedTask;
        }
    }

    private readonly Memoria _mem = new();
    private readonly ModeracaoService _service;

    private const int IdAdmin = 1;
    private const int IdOutroAdmin = 2;
    private const int IdModerador = 3;
    private const int IdOutroModerador = 4;
    private const int IdRegular = 5;

    private static readonly MotivoModeracaoRequestDto Motivo = new()
    {
        Motivo = "Conteúdo ofensivo",
    };

    public ModeracaoServiceTests()
    {
        _mem.Usuarios.AddRange([
            CriarUsuario(IdAdmin, "Admin Bruno", TipoPerfilUsuario.Admin),
            CriarUsuario(IdOutroAdmin, "Admin Lucas", TipoPerfilUsuario.Admin),
            CriarUsuario(IdModerador, "Cleitin", TipoPerfilUsuario.Moderador),
            CriarUsuario(IdOutroModerador, "Mod Dois", TipoPerfilUsuario.Moderador),
            CriarUsuario(IdRegular, "Jogador", TipoPerfilUsuario.Regular),
        ]);

        _mem.Posts.Add(
            new Post
            {
                IdPost = 10,
                IdUsuario = IdRegular,
                IdJogo = 1,
                Titulo = "Review de Hades",
                Fogueiras = 4,
                Conteudo = "Muito bom",
                TipoPost = [],
                DataCriacao = DateTime.UtcNow,
            }
        );
        _mem.Posts.Add(
            new Post
            {
                IdPost = 11,
                IdUsuario = IdOutroModerador,
                IdJogo = 1,
                Titulo = "Review do moderador",
                Fogueiras = 3,
                Conteudo = "Ok",
                TipoPost = [],
                DataCriacao = DateTime.UtcNow,
            }
        );
        _mem.Comentarios.Add(
            new Comentario
            {
                IdComentario = 20,
                IdPost = 10,
                IdUsuario = IdRegular,
                Conteudo = "O chefe final morre no fim",
                DataCriacao = DateTime.UtcNow,
            }
        );

        _service = new ModeracaoService(
            new FakeModeracaoRepository(_mem),
            new FakePostService(_mem),
            new FakeContaRepository(_mem),
            new FakeEmailBanidoRepository(_mem)
        );
    }

    private static Usuario CriarUsuario(int id, string nome, TipoPerfilUsuario perfil) =>
        new()
        {
            Id = id,
            Nome = nome,
            Email = $"usuario{id}@checkpoint.gg",
            Senha = "hash",
            TipoPerfil = perfil,
        };

    private Usuario Usuario(int id) => _mem.Usuarios.Single(u => u.Id == id);

    // ---------- Remoção de conteúdo ----------

    [Fact]
    public async Task ModeradorRemovePost_RegistraAcaoAvisaAutorEAdmins()
    {
        await _service.RemoverPostAsync(10, IdModerador, Motivo);

        Assert.True(_mem.Posts.Single(p => p.IdPost == 10).PostDeletado);

        var acao = Assert.Single(_mem.Acoes);
        Assert.Equal(TipoAcaoModeracao.PostRemovido, acao.Tipo);
        Assert.Equal(IdModerador, acao.IdModerador);
        Assert.Equal(IdRegular, acao.IdUsuarioAlvo);
        Assert.Equal("Conteúdo ofensivo", acao.Motivo);

        var avisoAutor = Assert.Single(_mem.Notificacoes, n => n.IdUsuarioDestino == IdRegular);
        Assert.Equal(TipoNotificacao.PostRemovidoPorModeracao, avisoAutor.Tipo);
        Assert.Contains("Conteúdo ofensivo", avisoAutor.Mensagem);

        var avisosAdmins = _mem
            .Notificacoes.Where(n => n.Tipo == TipoNotificacao.AcaoModeracaoRegistrada)
            .ToList();
        Assert.Equal([IdAdmin, IdOutroAdmin], avisosAdmins.Select(n => n.IdUsuarioDestino).Order());
        Assert.All(avisosAdmins, n =>
            Assert.Contains("Cleitin removeu a review \"Review de Hades\" de Jogador", n.Mensagem)
        );
    }

    [Fact]
    public async Task AdminAgindo_NaoRecebeAvisoDaPropriaAcao()
    {
        await _service.RemoverPostAsync(10, IdAdmin, Motivo);

        var avisosAdmins = _mem
            .Notificacoes.Where(n => n.Tipo == TipoNotificacao.AcaoModeracaoRegistrada)
            .ToList();
        Assert.Equal(IdOutroAdmin, Assert.Single(avisosAdmins).IdUsuarioDestino);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ruim")]
    public async Task RemoverSemMotivoSuficiente_LancaValidationSemRemover(string motivo)
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.RemoverPostAsync(
                10,
                IdModerador,
                new MotivoModeracaoRequestDto { Motivo = motivo }
            )
        );

        Assert.False(_mem.Posts.Single(p => p.IdPost == 10).PostDeletado);
        Assert.Empty(_mem.Acoes);
    }

    [Fact]
    public async Task JogadorRegular_NaoPodeModerar()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.RemoverPostAsync(10, IdRegular, Motivo)
        );
    }

    [Fact]
    public async Task ModeradorSuspenso_NaoPodeModerar()
    {
        Usuario(IdModerador).SuspensoAte = DateTime.UtcNow.AddHours(1);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.RemoverPostAsync(10, IdModerador, Motivo)
        );
    }

    [Fact]
    public async Task ModeradorNaoRemovePostDeOutroModerador_AdminRemove()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.RemoverPostAsync(11, IdModerador, Motivo)
        );

        await _service.RemoverPostAsync(11, IdAdmin, Motivo);
        Assert.True(_mem.Posts.Single(p => p.IdPost == 11).PostDeletado);
    }

    [Fact]
    public async Task RemoverPostJaRemovido_LancaNotFound()
    {
        await _service.RemoverPostAsync(10, IdModerador, Motivo);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.RemoverPostAsync(10, IdModerador, Motivo)
        );
    }

    [Fact]
    public async Task ModeradorRemoveComentario_AvisaAutorComLinkDaReview()
    {
        await _service.RemoverComentarioAsync(20, IdModerador, Motivo);

        Assert.True(_mem.Comentarios.Single().ComentarioDeletado);
        Assert.Equal(TipoAcaoModeracao.ComentarioRemovido, Assert.Single(_mem.Acoes).Tipo);
        var aviso = Assert.Single(_mem.Notificacoes, n => n.IdUsuarioDestino == IdRegular);
        Assert.Equal(TipoNotificacao.ComentarioRemovidoPorModeracao, aviso.Tipo);
        Assert.Equal("/review/10", aviso.LinkDestino);
    }

    // ---------- Spoiler ----------

    [Fact]
    public async Task MarcarSpoilerNoComentario_CensuraERegistra()
    {
        var resposta = await _service.AlterarSpoilerComentarioAsync(
            20,
            IdModerador,
            new AlterarSpoilerComentarioRequestDto { TemSpoiler = true }
        );

        Assert.True(resposta.TemSpoiler);
        Assert.True(_mem.Comentarios.Single().TemSpoiler);
        Assert.Equal(TipoAcaoModeracao.SpoilerComentarioAlterado, Assert.Single(_mem.Acoes).Tipo);
        Assert.Contains(_mem.Notificacoes, n =>
            n.IdUsuarioDestino == IdRegular && n.Tipo == TipoNotificacao.SpoilerAlteradoNoComentario
        );
    }

    [Fact]
    public async Task MarcarSpoilerNoPost_CensuraERegistra()
    {
        var resposta = await _service.AlterarSpoilerPostAsync(
            10,
            IdModerador,
            new AlterarSpoilerPostRequestDto { TemSpoiler = true }
        );

        Assert.True(resposta.TemSpoiler);
        Assert.Equal(TipoAcaoModeracao.SpoilerPostAlterado, Assert.Single(_mem.Acoes).Tipo);
        Assert.Contains(_mem.Notificacoes, n =>
            n.Tipo == TipoNotificacao.AcaoModeracaoRegistrada
            && n.Mensagem.Contains("marcou como spoiler")
        );
    }

    [Fact]
    public async Task SpoilerEmPostRemovido_LancaValidation()
    {
        _mem.Posts.Single(p => p.IdPost == 10).PostDeletado = true;

        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.AlterarSpoilerPostAsync(
                10,
                IdModerador,
                new AlterarSpoilerPostRequestDto { TemSpoiler = true }
            )
        );
    }

    // ---------- Penalidade ----------

    [Fact]
    public async Task SuspenderJogador_DefinePrazoAvisaJogadorEAdmins()
    {
        var antes = DateTime.UtcNow;

        var situacao = await _service.SuspenderUsuarioAsync(
            IdRegular,
            IdModerador,
            new SuspenderUsuarioRequestDto { DuracaoHoras = 72, Motivo = "Spam nos comentários" }
        );

        Assert.True(situacao.Suspenso);
        Assert.InRange(
            Usuario(IdRegular).SuspensoAte!.Value,
            antes.AddHours(72),
            DateTime.UtcNow.AddHours(72)
        );

        var aviso = Assert.Single(_mem.Notificacoes, n => n.IdUsuarioDestino == IdRegular);
        Assert.Equal(TipoNotificacao.ContaSuspensa, aviso.Tipo);
        Assert.Contains("3 dias", aviso.Mensagem);
        Assert.Contains("Spam nos comentários", aviso.Mensagem);

        Assert.Contains(_mem.Notificacoes, n =>
            n.Tipo == TipoNotificacao.AcaoModeracaoRegistrada
            && n.Mensagem.StartsWith("Cleitin suspendeu Jogador por 3 dias")
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(24 * 365 + 1)]
    public async Task SuspenderComDuracaoInvalida_LancaValidation(int horas)
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.SuspenderUsuarioAsync(
                IdRegular,
                IdModerador,
                new SuspenderUsuarioRequestDto
                {
                    DuracaoHoras = horas,
                    Motivo = "Spam nos comentários",
                }
            )
        );
    }

    [Fact]
    public async Task Hierarquia_DaPenalidade()
    {
        var pedido = new SuspenderUsuarioRequestDto
        {
            DuracaoHoras = 1,
            Motivo = "Teste de hierarquia",
        };

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.SuspenderUsuarioAsync(IdOutroModerador, IdModerador, pedido)
        );
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.SuspenderUsuarioAsync(IdAdmin, IdModerador, pedido)
        );
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.SuspenderUsuarioAsync(IdOutroAdmin, IdAdmin, pedido)
        );
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.SuspenderUsuarioAsync(IdModerador, IdModerador, pedido)
        );

        await _service.SuspenderUsuarioAsync(IdModerador, IdAdmin, pedido);
        Assert.NotNull(Usuario(IdModerador).SuspensoAte);
    }

    [Fact]
    public async Task RemoverSuspensao_LiberaJogador()
    {
        Usuario(IdRegular).SuspensoAte = DateTime.UtcNow.AddDays(2);

        var situacao = await _service.RemoverSuspensaoAsync(IdRegular, IdModerador);

        Assert.False(situacao.Suspenso);
        Assert.Null(Usuario(IdRegular).SuspensoAte);
        Assert.Contains(_mem.Notificacoes, n =>
            n.IdUsuarioDestino == IdRegular && n.Tipo == TipoNotificacao.SuspensaoRemovida
        );
    }

    [Fact]
    public async Task RemoverSuspensaoDeQuemNaoEstaSuspenso_LancaValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.RemoverSuspensaoAsync(IdRegular, IdModerador)
        );
    }

    [Fact]
    public async Task Situacao_InformaAcoesPermitidasParaModeradorEAdmin()
    {
        var vistoPeloModerador = await _service.ObterSituacaoUsuarioAsync(IdRegular, IdModerador);
        Assert.True(vistoPeloModerador.PodeSuspender);
        Assert.False(vistoPeloModerador.PodeBanir);
        Assert.False(vistoPeloModerador.PodeRebaixar);

        var moderadorVistoPeloAdmin = await _service.ObterSituacaoUsuarioAsync(
            IdModerador,
            IdAdmin
        );
        Assert.True(moderadorVistoPeloAdmin.PodeSuspender);
        Assert.True(moderadorVistoPeloAdmin.PodeBanir);
        Assert.True(moderadorVistoPeloAdmin.PodeRebaixar);

        var adminVistoPeloModerador = await _service.ObterSituacaoUsuarioAsync(
            IdAdmin,
            IdModerador
        );
        Assert.False(adminVistoPeloModerador.PodeSuspender);
    }

    // ---------- Admin ----------

    [Fact]
    public async Task AdminBane_ExcluiContaBloqueiaEmailEAvisaOutrosAdmins()
    {
        var emailOriginal = Usuario(IdRegular).Email;

        await _service.BanirUsuarioAsync(
            IdRegular,
            IdAdmin,
            new MotivoModeracaoRequestDto { Motivo = "Golpe contra outros jogadores" }
        );

        Assert.True(Usuario(IdRegular).ContaDeletada);
        Assert.Contains(emailOriginal, _mem.EmailsBanidos);
        var acao = Assert.Single(_mem.Acoes);
        Assert.Equal(TipoAcaoModeracao.UsuarioBanido, acao.Tipo);
        Assert.Equal(IdOutroAdmin, Assert.Single(_mem.Notificacoes).IdUsuarioDestino);
    }

    [Fact]
    public async Task ModeradorNaoBane()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.BanirUsuarioAsync(
                IdRegular,
                IdModerador,
                new MotivoModeracaoRequestDto { Motivo = "Golpe contra outros" }
            )
        );

        Assert.False(Usuario(IdRegular).ContaDeletada);
    }

    [Fact]
    public async Task AdminNaoBaneOutroAdmin()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.BanirUsuarioAsync(
                IdOutroAdmin,
                IdAdmin,
                new MotivoModeracaoRequestDto { Motivo = "Motivo qualquer" }
            )
        );
    }

    [Fact]
    public async Task AdminTiraModerador_AvisaModeradorERegistra()
    {
        await _service.RebaixarModeradorAsync(IdModerador, IdAdmin);

        Assert.Equal(TipoPerfilUsuario.Regular, Usuario(IdModerador).TipoPerfil);
        Assert.Equal(TipoAcaoModeracao.ModeradorRebaixado, Assert.Single(_mem.Acoes).Tipo);
        Assert.Contains(_mem.Notificacoes, n =>
            n.IdUsuarioDestino == IdModerador && n.Tipo == TipoNotificacao.ModeradorRebaixado
        );
    }

    [Fact]
    public async Task TirarDaModeracao_RevogaASolicitacaoAprovada()
    {
        var solicitacao = new SolicitacaoModerador
        {
            Id = 7,
            IdUsuarioSolicitante = IdModerador,
            Motivo = "Quero ajudar a comunidade",
            Status = StatusSolicitacaoModerador.Aprovada,
        };
        _mem.Solicitacoes.Add(solicitacao);

        await _service.RebaixarModeradorAsync(IdModerador, IdAdmin);

        Assert.Equal(StatusSolicitacaoModerador.Revogada, solicitacao.Status);
    }

    [Fact]
    public async Task Rebaixar_RegrasDePermissao()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.RebaixarModeradorAsync(IdOutroModerador, IdModerador)
        );
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.RebaixarModeradorAsync(IdAdmin, IdAdmin)
        );
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.RebaixarModeradorAsync(IdRegular, IdAdmin)
        );
    }

    [Fact]
    public async Task HistoricoEModeradores_SomenteAdmin()
    {
        await _service.RemoverPostAsync(10, IdModerador, Motivo);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.ListarHistoricoAsync(IdModerador)
        );
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.ListarModeradoresAsync(IdModerador)
        );

        var historico = await _service.ListarHistoricoAsync(IdAdmin);
        Assert.Equal("PostRemovido", Assert.Single(historico).Tipo);
        Assert.Equal("Cleitin", historico[0].NomeModerador);

        var moderadores = await _service.ListarModeradoresAsync(IdAdmin);
        Assert.Equal(1, moderadores.Single(m => m.Id == IdModerador).TotalAcoes);
    }

    [Theory]
    [InlineData(1, "1 hora")]
    [InlineData(12, "12 horas")]
    [InlineData(24, "1 dia")]
    [InlineData(168, "7 dias")]
    public void DescreverDuracao_TextoAmigavel(int horas, string esperado)
    {
        Assert.Equal(esperado, ModeracaoService.DescreverDuracao(horas));
    }
}
