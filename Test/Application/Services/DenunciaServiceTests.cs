using Application.Dtos.Denuncias.Requests;
using Application.Dtos.Moderacao.Requests;
using Application.Dtos.Moderacao.Responses;
using Application.Interfaces;
using Application.Services;
using Domain.Dtos.Denuncias.Commands;
using Domain.Dtos.Denuncias.Respost;
using Domain.Dtos.Moderacao.Respost;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Dtos.Notificacoes.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Model;
using Xunit;

namespace Test.Application.Services;

public class DenunciaServiceTests
{
    private sealed class FakeDenunciaRepository : IDenunciaRepository
    {
        private int _proximoId = 1;
        public List<Denuncia> Armazenadas { get; } = [];
        public Dictionary<int, Usuario> Usuarios { get; } = [];

        public Task<DenunciaRespostDto> CriarAsync(
            CriarDenunciaCommandDto command,
            CancellationToken cancellationToken = default
        )
        {
            var entidade = new Denuncia
            {
                IdDenuncia = _proximoId++,
                IdUsuarioDenunciante = command.IdUsuarioDenunciante,
                TipoAlvo = command.TipoAlvo,
                IdPost = command.IdPost,
                IdComentario = command.IdComentario,
                IdUsuarioAlvo = command.IdUsuarioAlvo,
                Categoria = command.Categoria,
                Descricao = command.Descricao,
                Status = StatusDenuncia.Pendente,
                DataCriacao = DateTime.UtcNow,
            };
            Armazenadas.Add(entidade);
            return Task.FromResult(Mapear(entidade));
        }

        public Task<bool> ExisteDenunciaPendenteAsync(
            int idUsuarioDenunciante,
            TipoAlvoDenuncia tipoAlvo,
            int? idPost,
            int? idComentario,
            int? idUsuarioAlvo,
            CancellationToken cancellationToken = default
        )
        {
            var existe = Armazenadas.Any(d =>
                d.IdUsuarioDenunciante == idUsuarioDenunciante
                && d.TipoAlvo == tipoAlvo
                && d.Status == StatusDenuncia.Pendente
                && (
                    tipoAlvo switch
                    {
                        TipoAlvoDenuncia.Post => d.IdPost == idPost,
                        TipoAlvoDenuncia.Comentario => d.IdComentario == idComentario,
                        TipoAlvoDenuncia.Usuario => d.IdUsuarioAlvo == idUsuarioAlvo,
                        _ => false,
                    }
                )
            );
            return Task.FromResult(existe);
        }

        public Task<Denuncia?> ObterPorIdAsync(
            int idDenuncia,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(Armazenadas.FirstOrDefault(d => d.IdDenuncia == idDenuncia));

        public Task<DenunciaRespostDto?> ObterDetalhePorIdAsync(
            int idDenuncia,
            CancellationToken cancellationToken = default
        )
        {
            var encontrada = Armazenadas.FirstOrDefault(d => d.IdDenuncia == idDenuncia);
            return Task.FromResult(encontrada is null ? null : Mapear(encontrada));
        }

        public Task<IReadOnlyList<DenunciaRespostDto>> ListarAsync(
            StatusDenuncia? status = null,
            TipoAlvoDenuncia? tipoAlvo = null,
            int limite = 50,
            CancellationToken cancellationToken = default
        )
        {
            IEnumerable<Denuncia> query = Armazenadas;
            if (status.HasValue)
                query = query.Where(d => d.Status == status.Value);
            if (tipoAlvo.HasValue)
                query = query.Where(d => d.TipoAlvo == tipoAlvo.Value);

            IReadOnlyList<DenunciaRespostDto> resultado = query
                .OrderByDescending(d => d.IdDenuncia)
                .Take(limite)
                .Select(Mapear)
                .ToList();
            return Task.FromResult(resultado);
        }

        public Task<int> ContarPendentesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Armazenadas.Count(d => d.Status == StatusDenuncia.Pendente));

        public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        private DenunciaRespostDto Mapear(Denuncia d)
        {
            Usuarios.TryGetValue(d.IdUsuarioDenunciante, out var denunciante);
            Usuario? alvo =
                d.IdUsuarioAlvo.HasValue
                && Usuarios.TryGetValue(d.IdUsuarioAlvo.Value, out var uAlvo)
                    ? uAlvo
                    : null;
            Usuario? avaliador =
                d.IdAvaliador.HasValue && Usuarios.TryGetValue(d.IdAvaliador.Value, out var uAval)
                    ? uAval
                    : null;

            return new DenunciaRespostDto
            {
                IdDenuncia = d.IdDenuncia,
                IdUsuarioDenunciante = d.IdUsuarioDenunciante,
                NomeDenunciante = denunciante?.Nome ?? "Jogador",
                CodigoPublicoDenunciante = denunciante?.CodigoPublico ?? "USR1",
                TipoAlvo = d.TipoAlvo,
                IdPost = d.IdPost,
                IdComentario = d.IdComentario,
                IdUsuarioAlvo = d.IdUsuarioAlvo,
                NomeUsuarioAlvo = alvo?.Nome,
                CodigoPublicoUsuarioAlvo = alvo?.CodigoPublico,
                PreviaConteudoAlvo =
                    d.TipoAlvo == TipoAlvoDenuncia.Usuario ? alvo?.Nome : "Prévia do conteúdo",
                LinkAlvo =
                    d.TipoAlvo == TipoAlvoDenuncia.Usuario
                        ? $"/perfil/{alvo?.CodigoPublico}"
                        : $"/review/{d.IdPost}",
                Categoria = d.Categoria,
                Descricao = d.Descricao,
                Status = d.Status,
                IdAvaliador = d.IdAvaliador,
                NomeAvaliador = avaliador?.Nome,
                ObservacaoResolucao = d.ObservacaoResolucao,
                DataCriacao = d.DataCriacao,
                DataResolucao = d.DataResolucao,
            };
        }
    }

    private sealed class FakeModeracaoRepository : IModeracaoRepository
    {
        public Dictionary<int, Usuario> Usuarios { get; } = [];
        public Dictionary<int, Post> Posts { get; } = [];
        public Dictionary<int, Comentario> Comentarios { get; } = [];
        public List<AcaoModeracao> AcoesRegistradas { get; } = [];
        public List<CriarNotificacaoCommandDto> NotificacoesRegistradas { get; } = [];
        public List<int> IdsAdmins { get; } = [1];

        public Task<Usuario?> ObterUsuarioAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(Usuarios.TryGetValue(idUsuario, out var u) ? u : null);

        public Task<Post?> ObterPostAsync(
            int idPost,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(Posts.TryGetValue(idPost, out var p) ? p : null);

        public Task<Comentario?> ObterComentarioAsync(
            int idComentario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(Comentarios.TryGetValue(idComentario, out var c) ? c : null);

        public Task<SolicitacaoModerador?> ObterUltimaSolicitacaoAprovadaAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<SolicitacaoModerador?>(null);

        public Task<IReadOnlyList<int>> ListarIdsAdminsAtivosAsync(
            int? excluirUsuarioId = null,
            CancellationToken cancellationToken = default
        )
        {
            IReadOnlyList<int> resultado = IdsAdmins
                .Where(id => !excluirUsuarioId.HasValue || id != excluirUsuarioId.Value)
                .ToList();
            return Task.FromResult(resultado);
        }

        public Task RegistrarAsync(
            AcaoModeracao acao,
            IReadOnlyList<CriarNotificacaoCommandDto> notificacoes,
            CancellationToken cancellationToken = default
        )
        {
            AcoesRegistradas.Add(acao);
            NotificacoesRegistradas.AddRange(notificacoes);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AcaoModeracaoRespostDto>> ListarHistoricoAsync(
            int limite,
            int? idUsuarioAlvo = null,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<AcaoModeracaoRespostDto>>([]);

        public Task<IReadOnlyList<ModeradorRespostDto>> ListarModeradoresAsync(
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<ModeradorRespostDto>>([]);
    }

    private sealed class FakeNotificacaoRepository : INotificacaoRepository
    {
        public List<CriarNotificacaoCommandDto> CriadasEmLote { get; } = [];
        public List<int> IdsModeradoresEAdmins { get; } = [1, 2];

        public Task<NotificacaoRespostDto> CriarAsync(
            CriarNotificacaoCommandDto command,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task CriarEmLoteAsync(
            IEnumerable<CriarNotificacaoCommandDto> commands,
            CancellationToken cancellationToken = default
        )
        {
            CriadasEmLote.AddRange(commands);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<NotificacaoRespostDto>> ListarPorUsuarioAsync(
            int idUsuario,
            bool apenasNaoLidas = false,
            int limite = 30,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<NotificacaoRespostDto>>([]);

        public Task<int> ContarNaoLidasAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(0);

        public Task<NotificacaoRespostDto?> MarcarComoLidaAsync(
            int idNotificacao,
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<NotificacaoRespostDto?>(null);

        public Task<int> MarcarTodasComoLidasAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(0);

        public Task<bool> ExcluirAsync(
            int idNotificacao,
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(false);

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
        ) => Task.FromResult<string?>(null);
    }

    private sealed class FakeModeracaoService : IModeracaoService
    {
        public List<(int IdPost, string Motivo)> PostsRemovidos { get; } = [];
        public List<(int IdComentario, string Motivo)> ComentariosRemovidos { get; } = [];
        public List<(int IdPost, bool TemSpoiler)> SpoilersPostAlterados { get; } = [];
        public List<(int IdComentario, bool TemSpoiler)> SpoilersComentarioAlterados { get; } = [];

        public Task RemoverPostAsync(
            int idPost,
            int idAtor,
            MotivoModeracaoRequestDto request,
            CancellationToken cancellationToken = default
        )
        {
            PostsRemovidos.Add((idPost, request.Motivo));
            return Task.CompletedTask;
        }

        public Task RemoverComentarioAsync(
            int idComentario,
            int idAtor,
            MotivoModeracaoRequestDto request,
            CancellationToken cancellationToken = default
        )
        {
            ComentariosRemovidos.Add((idComentario, request.Motivo));
            return Task.CompletedTask;
        }

        public Task<PostSpoilerResponseDto> AlterarSpoilerPostAsync(
            int idPost,
            int idAtor,
            AlterarSpoilerPostRequestDto request,
            CancellationToken cancellationToken = default
        )
        {
            SpoilersPostAlterados.Add((idPost, request.TemSpoiler));
            return Task.FromResult(
                new PostSpoilerResponseDto
                {
                    IdPost = idPost,
                    Titulo = "Review",
                    TemSpoiler = request.TemSpoiler,
                }
            );
        }

        public Task<ComentarioSpoilerResponseDto> AlterarSpoilerComentarioAsync(
            int idComentario,
            int idAtor,
            AlterarSpoilerComentarioRequestDto request,
            CancellationToken cancellationToken = default
        )
        {
            SpoilersComentarioAlterados.Add((idComentario, request.TemSpoiler));
            return Task.FromResult(
                new ComentarioSpoilerResponseDto
                {
                    IdComentario = idComentario,
                    IdPost = 42,
                    TemSpoiler = request.TemSpoiler,
                }
            );
        }

        public Task<SituacaoUsuarioModeracaoResponseDto> ObterSituacaoUsuarioAsync(
            int idUsuarioAlvo,
            int idAtor,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<SituacaoUsuarioModeracaoResponseDto> SuspenderUsuarioAsync(
            int idUsuarioAlvo,
            int idAtor,
            SuspenderUsuarioRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<SituacaoUsuarioModeracaoResponseDto> RemoverSuspensaoAsync(
            int idUsuarioAlvo,
            int idAtor,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task BanirUsuarioAsync(
            int idUsuarioAlvo,
            int idAdmin,
            MotivoModeracaoRequestDto request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task RebaixarModeradorAsync(
            int idUsuarioAlvo,
            int idAdmin,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<AcaoModeracaoResponseDto>> ListarHistoricoAsync(
            int idAdmin,
            int limite = 50,
            int? idUsuarioAlvo = null,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<IReadOnlyList<ModeradorResponseDto>> ListarModeradoresAsync(
            int idAdmin,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();
    }

    private static (
        DenunciaService Service,
        FakeDenunciaRepository DenunciaRepo,
        FakeModeracaoRepository ModRepo,
        FakeNotificacaoRepository NotifRepo,
        FakeModeracaoService ModService
    ) CriarCenario()
    {
        var denunciaRepo = new FakeDenunciaRepository();
        var modRepo = new FakeModeracaoRepository();
        var notifRepo = new FakeNotificacaoRepository();
        var modService = new FakeModeracaoService();

        var admin = new Usuario
        {
            Id = 1,
            Nome = "Admin",
            Email = "admin@cp.gg",
            Senha = "h",
            TipoPerfil = TipoPerfilUsuario.Admin,
            CodigoPublico = "ADM001",
        };
        var mod = new Usuario
        {
            Id = 2,
            Nome = "Bruno Mod",
            Email = "mod@cp.gg",
            Senha = "h",
            TipoPerfil = TipoPerfilUsuario.Moderador,
            CodigoPublico = "MOD002",
        };
        var denunciante = new Usuario
        {
            Id = 10,
            Nome = "Lucas",
            Email = "lucas@cp.gg",
            Senha = "h",
            TipoPerfil = TipoPerfilUsuario.Regular,
            CodigoPublico = "USR010",
        };
        var alvoRegular = new Usuario
        {
            Id = 20,
            Nome = "Jogador Alvo",
            Email = "alvo@cp.gg",
            Senha = "h",
            TipoPerfil = TipoPerfilUsuario.Regular,
            CodigoPublico = "USR020",
        };

        foreach (var u in new[] { admin, mod, denunciante, alvoRegular })
        {
            denunciaRepo.Usuarios[u.Id] = u;
            modRepo.Usuarios[u.Id] = u;
        }

        modRepo.Posts[42] = new Post
        {
            IdPost = 42,
            IdUsuario = 20,
            IdJogo = 1,
            Titulo = "Review problemática",
            Conteudo = "Texto ofensivo sem spoiler",
            Fogueiras = 2,
            TipoPost = [Generos.Acao],
            DataCriacao = DateTime.UtcNow,
        };

        modRepo.Comentarios[77] = new Comentario
        {
            IdComentario = 77,
            IdPost = 42,
            IdUsuario = 20,
            Conteudo = "Comentário com spoiler do final",
            DataCriacao = DateTime.UtcNow,
        };

        var service = new DenunciaService(denunciaRepo, modRepo, notifRepo, modService);
        return (service, denunciaRepo, modRepo, notifRepo, modService);
    }

    [Fact]
    public async Task CriarAsync_PostDeUsuarioRegular_CriaDenunciaENotificaModeradoresEAdmins()
    {
        var (service, denunciaRepo, _, notifRepo, _) = CriarCenario();

        var resposta = await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Post",
                IdAlvo = 42,
                Categoria = "OfensivoOuAssedio",
                Descricao = "A review contém xingamentos direcionados a outros jogadores.",
            }
        );

        Assert.Equal("Pendente", resposta.Status);
        Assert.Equal("Post", resposta.TipoAlvo);
        Assert.Equal("OfensivoOuAssedio", resposta.Categoria);
        Assert.Single(denunciaRepo.Armazenadas);
        Assert.Equal(2, notifRepo.CriadasEmLote.Count);
        Assert.All(notifRepo.CriadasEmLote, n =>
        {
            Assert.Equal(TipoNotificacao.NovaDenuncia, n.Tipo);
            Assert.Equal("/configuracoes", n.LinkDestino);
        });
    }

    [Fact]
    public async Task CriarAsync_DescricaoCurtaOuDuplicadaOuAutoDenunciaOuModerador_RejeitaCorretamente()
    {
        var (service, _, _, _, _) = CriarCenario();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CriarAsync(
                10,
                new CriarDenunciaRequestDto
                {
                    TipoAlvo = "Post",
                    IdAlvo = 42,
                    Categoria = "Spam",
                    Descricao = "curto",
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CriarAsync(
                20,
                new CriarDenunciaRequestDto
                {
                    TipoAlvo = "Post",
                    IdAlvo = 42,
                    Categoria = "Spam",
                    Descricao = "Tentando denunciar meu próprio post.",
                }
            )
        );

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.CriarAsync(
                10,
                new CriarDenunciaRequestDto
                {
                    TipoAlvo = "Usuario",
                    IdAlvo = 2,
                    Categoria = "Outro",
                    Descricao = "Tentando denunciar um moderador na fase 1.",
                }
            )
        );

        await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Usuario",
                IdAlvo = 20,
                Categoria = "Spam",
                Descricao = "Conta espalhando links suspeitos na comunidade.",
            }
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CriarAsync(
                10,
                new CriarDenunciaRequestDto
                {
                    TipoAlvo = "Usuario",
                    IdAlvo = 20,
                    Categoria = "Spam",
                    Descricao = "Enviando segunda denúncia aberta para o mesmo perfil.",
                }
            )
        );
    }

    [Fact]
    public async Task ResolverAsync_ComRemoverConteudo_ChamaModeracaoServiceGravaHistoricoENotificaDenunciante()
    {
        var (service, _, modRepo, _, modService) = CriarCenario();

        var criada = await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Post",
                IdAlvo = 42,
                Categoria = "OfensivoOuAssedio",
                Descricao = "Review com linguagem muito ofensiva contra jogadores.",
            }
        );

        var resolvida = await service.ResolverAsync(
            criada.IdDenuncia,
            2,
            new ResolverDenunciaRequestDto
            {
                Acao = "RemoverConteudo",
                Observacao = "Violou as regras de convivência da comunidade.",
            }
        );

        Assert.Equal("Resolvida", resolvida.Status);
        Assert.Equal("Bruno Mod", resolvida.NomeAvaliador);
        Assert.Single(modService.PostsRemovidos);
        Assert.Equal(42, modService.PostsRemovidos[0].IdPost);

        Assert.Single(modRepo.AcoesRegistradas);
        Assert.Equal(TipoAcaoModeracao.DenunciaResolvida, modRepo.AcoesRegistradas[0].Tipo);

        var notifDenunciante = Assert.Single(modRepo.NotificacoesRegistradas, n =>
            n.IdUsuarioDestino == 10
        );
        Assert.Equal(TipoNotificacao.DenunciaAnalisada, notifDenunciante.Tipo);
        Assert.Null(notifDenunciante.IdUsuarioOrigem);
    }

    [Fact]
    public async Task ResolverAsync_ComMarcarSpoilerEmComentario_ChamaAlterarSpoilerComentario()
    {
        var (service, _, _, _, modService) = CriarCenario();

        var criada = await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Comentario",
                IdAlvo = 77,
                Categoria = "SpoilerSemAviso",
                Descricao = "Conta todo o final secreto do jogo sem marcar spoiler.",
            }
        );

        var resolvida = await service.ResolverAsync(
            criada.IdDenuncia,
            2,
            new ResolverDenunciaRequestDto
            {
                Acao = "MarcarSpoiler",
                Observacao = "Marcado como spoiler para proteger quem ainda está jogando.",
            }
        );

        Assert.Equal("Resolvida", resolvida.Status);
        Assert.Single(modService.SpoilersComentarioAlterados);
        Assert.Equal((77, true), modService.SpoilersComentarioAlterados[0]);
    }

    [Fact]
    public async Task DescartarAsync_MarcaComoDescartadaRegistraHistoricoENotificaDenunciante()
    {
        var (service, _, modRepo, _, _) = CriarCenario();

        var criada = await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Usuario",
                IdAlvo = 20,
                Categoria = "Outro",
                Descricao = "Perfil suspeito mas na verdade era apenas um nickname diferente.",
            }
        );

        var descartada = await service.DescartarAsync(
            criada.IdDenuncia,
            2,
            new DescartarDenunciaRequestDto { Observacao = "Não houve violação das diretrizes." }
        );

        Assert.Equal("Descartada", descartada.Status);
        Assert.Single(modRepo.AcoesRegistradas);
        Assert.Equal(TipoAcaoModeracao.DenunciaDescartada, modRepo.AcoesRegistradas[0].Tipo);
        Assert.Contains(modRepo.NotificacoesRegistradas, n =>
            n.IdUsuarioDestino == 10 && n.Tipo == TipoNotificacao.DenunciaAnalisada
        );
    }

    [Fact]
    public async Task ResolverAsync_ComRemoverConteudo_NaoDuplicaNotificacaoDosAdmins()
    {
        var (service, _, modRepo, _, _) = CriarCenario();

        var criada = await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Post",
                IdAlvo = 42,
                Categoria = "OfensivoOuAssedio",
                Descricao = "Review com linguagem muito ofensiva contra jogadores.",
            }
        );

        await service.ResolverAsync(
            criada.IdDenuncia,
            2,
            new ResolverDenunciaRequestDto { Acao = "RemoverConteudo" }
        );

        // O ModeracaoService já avisa os admins sobre a remoção
        Assert.DoesNotContain(modRepo.NotificacoesRegistradas, n =>
            n.Tipo == TipoNotificacao.AcaoModeracaoRegistrada
        );
    }

    [Fact]
    public async Task ResolverAsync_ApenasResolver_NotificaAdmins()
    {
        var (service, _, modRepo, _, _) = CriarCenario();

        var criada = await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Usuario",
                IdAlvo = 20,
                Categoria = "Spam",
                Descricao = "Perfil divulgando links suspeitos em todo lugar.",
            }
        );

        await service.ResolverAsync(
            criada.IdDenuncia,
            2,
            new ResolverDenunciaRequestDto { Acao = "ApenasResolver" }
        );

        Assert.Contains(modRepo.NotificacoesRegistradas, n =>
            n.IdUsuarioDestino == 1 && n.Tipo == TipoNotificacao.AcaoModeracaoRegistrada
        );
    }

    [Fact]
    public async Task ResolverAsync_ComMarcarSpoilerEmReviewJaRemovida_NaoAlteraSpoilerEConclui()
    {
        var (service, denunciaRepo, modRepo, _, modService) = CriarCenario();

        var criada = await service.CriarAsync(
            10,
            new CriarDenunciaRequestDto
            {
                TipoAlvo = "Post",
                IdAlvo = 42,
                Categoria = "SpoilerSemAviso",
                Descricao = "Review revela o final do jogo sem nenhum aviso.",
            }
        );

        var post = modRepo.Posts[42];
        post.PostDeletado = true;
        denunciaRepo.Armazenadas.Single(d => d.IdDenuncia == criada.IdDenuncia).Post = post;

        var resolvida = await service.ResolverAsync(
            criada.IdDenuncia,
            2,
            new ResolverDenunciaRequestDto { Acao = "MarcarSpoiler" }
        );

        Assert.Equal("Resolvida", resolvida.Status);
        Assert.Empty(modService.SpoilersPostAlterados);
    }
}
