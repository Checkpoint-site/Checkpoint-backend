using Application.Dtos.Notificacoes.Responses;
using Application.Dtos.Usuarios.Requests;
using Application.Interfaces;
using Application.Services;
using Domain.Dtos.Catalogo;
using Domain.Dtos.Catalogo.Commands;
using Domain.Dtos.Catalogo.Respost;
using Domain.Dtos.Diario.Commands;
using Domain.Dtos.Diario.Respost;
using Domain.Dtos.Estantes.Commands;
using Domain.Dtos.Estantes.Respost;
using Domain.Dtos.Posts.Commands;
using Domain.Dtos.Posts.Respost;
using Domain.Dtos.Usuarios.Commands;
using Domain.Dtos.Usuarios.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;

namespace Test.Application.Services;

public class UsuarioPerfilServiceTests
{
    private sealed class EstadoMemoriaPerfil
    {
        public readonly Dictionary<
            int,
            (string Nome, string Email, string? FotoPerfil, string? Bio)
        > Usuarios = new()
        {
            [1] = ("Bruno Diniz", "bruno@checkpoint.gg", null, "Explorador de RPGs"),
            [2] = ("Cleitin", "cleitin@checkpoint.gg", null, null),
        };

        public readonly Dictionary<
            int,
            (byte[] Dados, string ContentType, DateTime Data)
        > FotosBinarias = [];
        public readonly HashSet<(int IdSeguidor, int IdSeguido)> RelacoesSeguir = [];
        public readonly List<RegistroDiarioRespostDto> RegistrosDiario = [];
        public readonly Dictionary<int, FavoritosRespostDto> Favoritos = [];
        public readonly Dictionary<int, PretendeJogarRespostDto> PretendeJogar = [];
        public readonly List<JogoCatalogoRespostDto> Jogos = [];
        public readonly List<PostDetalheRespostDto> Posts = [];
        public bool FotoSegura = true;
    }

    private sealed class FakeUsuarioPerfilRepo(EstadoMemoriaPerfil mem) : IUsuarioPerfilRepository
    {
        public Task<PerfilProprioRespostDto?> ObterMeuPerfilAsync(
            int idUsuario,
            CancellationToken ct = default
        )
        {
            if (!mem.Usuarios.TryGetValue(idUsuario, out var u))
            {
                return Task.FromResult<PerfilProprioRespostDto?>(null);
            }

            return Task.FromResult<PerfilProprioRespostDto?>(
                new PerfilProprioRespostDto
                {
                    IdUsuario = idUsuario,
                    Nome = u.Nome,
                    Email = u.Email,
                    TipoPerfil = TipoPerfilUsuario.Regular,
                    FotoPerfil = u.FotoPerfil,
                    BiografiaGamer = u.Bio,
                    QuantidadeSeguidores = mem.RelacoesSeguir.Count(r => r.IdSeguido == idUsuario),
                    QuantidadeSeguindo = mem.RelacoesSeguir.Count(r => r.IdSeguidor == idUsuario),
                }
            );
        }

        public Task<PerfilProprioRespostDto> AtualizarMeuPerfilAsync(
            AtualizarPerfilUsuarioCommandDto command,
            CancellationToken ct = default
        )
        {
            if (!mem.Usuarios.TryGetValue(command.IdUsuario, out var u))
            {
                throw new NotFoundException("Usuário não encontrado.");
            }

            mem.Usuarios[command.IdUsuario] = (
                command.Nome,
                u.Email,
                u.FotoPerfil,
                command.BiografiaGamer
            );
            return ObterMeuPerfilAsync(command.IdUsuario, ct)!;
        }

        public Task<string> SalvarFotoPerfilAsync(
            SalvarFotoPerfilCommandDto command,
            CancellationToken ct = default
        )
        {
            if (!mem.Usuarios.TryGetValue(command.IdUsuario, out var u))
            {
                throw new NotFoundException("Usuário não encontrado.");
            }

            var agora = DateTime.UtcNow;
            var rota = $"/api/v1/usuarios/{command.IdUsuario}/foto?v={agora.Ticks}";
            mem.FotosBinarias[command.IdUsuario] = (command.Dados, command.ContentType, agora);
            mem.Usuarios[command.IdUsuario] = (u.Nome, u.Email, rota, u.Bio);
            return Task.FromResult(rota);
        }

        public Task RemoverFotoPerfilAsync(int idUsuario, CancellationToken ct = default)
        {
            if (!mem.Usuarios.TryGetValue(idUsuario, out var u))
            {
                throw new NotFoundException("Usuário não encontrado.");
            }

            mem.FotosBinarias.Remove(idUsuario);
            mem.Usuarios[idUsuario] = (u.Nome, u.Email, null, u.Bio);
            return Task.CompletedTask;
        }

        public Task<FotoBinariaUsuarioRespostDto?> ObterFotoPerfilBinariaAsync(
            int idUsuario,
            CancellationToken ct = default
        )
        {
            if (!mem.FotosBinarias.TryGetValue(idUsuario, out var f))
            {
                return Task.FromResult<FotoBinariaUsuarioRespostDto?>(null);
            }

            return Task.FromResult<FotoBinariaUsuarioRespostDto?>(
                new FotoBinariaUsuarioRespostDto
                {
                    IdUsuario = idUsuario,
                    Dados = f.Dados,
                    ContentType = f.ContentType,
                    DataAtualizacao = f.Data,
                }
            );
        }

        public Task<IReadOnlyList<UsuarioConexaoRespostDto>> ListarSeguidoresAsync(
            int idUsuario,
            CancellationToken ct = default
        )
        {
            var lista = mem
                .RelacoesSeguir.Where(r =>
                    r.IdSeguido == idUsuario && mem.Usuarios.ContainsKey(r.IdSeguidor)
                )
                .Select(r => new UsuarioConexaoRespostDto
                {
                    IdUsuario = r.IdSeguidor,
                    Nome = mem.Usuarios[r.IdSeguidor].Nome,
                    FotoPerfil = mem.Usuarios[r.IdSeguidor].FotoPerfil,
                })
                .ToList();

            return Task.FromResult<IReadOnlyList<UsuarioConexaoRespostDto>>(lista);
        }

        public Task<IReadOnlyList<UsuarioConexaoRespostDto>> ListarSeguindoAsync(
            int idUsuario,
            CancellationToken ct = default
        )
        {
            var lista = mem
                .RelacoesSeguir.Where(r =>
                    r.IdSeguidor == idUsuario && mem.Usuarios.ContainsKey(r.IdSeguido)
                )
                .Select(r => new UsuarioConexaoRespostDto
                {
                    IdUsuario = r.IdSeguido,
                    Nome = mem.Usuarios[r.IdSeguido].Nome,
                    FotoPerfil = mem.Usuarios[r.IdSeguido].FotoPerfil,
                })
                .ToList();

            return Task.FromResult<IReadOnlyList<UsuarioConexaoRespostDto>>(lista);
        }

        public Task<ResultadoSeguirUsuarioRespostDto> SeguirAsync(
            int idSeguidor,
            int idSeguido,
            CancellationToken ct = default
        )
        {
            if (idSeguidor == idSeguido)
            {
                throw new ValidationException("Você não pode seguir o próprio perfil.");
            }

            if (!mem.Usuarios.ContainsKey(idSeguido))
            {
                throw new NotFoundException("Jogador não encontrado.");
            }

            var novaRelacao = mem.RelacoesSeguir.Add((idSeguidor, idSeguido));
            return Task.FromResult(
                new ResultadoSeguirUsuarioRespostDto
                {
                    IdAlvo = idSeguido,
                    Seguindo = true,
                    QuantidadeSeguidores = mem.RelacoesSeguir.Count(r => r.IdSeguido == idSeguido),
                    NovaRelacaoCriada = novaRelacao,
                }
            );
        }

        public Task<ResultadoSeguirUsuarioRespostDto> DeixarDeSeguirAsync(
            int idSeguidor,
            int idSeguido,
            CancellationToken ct = default
        )
        {
            if (idSeguidor == idSeguido)
            {
                throw new ValidationException("Operação inválida.");
            }

            mem.RelacoesSeguir.Remove((idSeguidor, idSeguido));
            return Task.FromResult(
                new ResultadoSeguirUsuarioRespostDto
                {
                    IdAlvo = idSeguido,
                    Seguindo = false,
                    QuantidadeSeguidores = mem.RelacoesSeguir.Count(r => r.IdSeguido == idSeguido),
                }
            );
        }

        public async Task<PerfilPublicoBaseRespostDto?> ObterPerfilPublicoBaseAsync(
            string identificador,
            int? idUsuarioVisitante = null,
            CancellationToken ct = default
        )
        {
            var limpo = identificador.Trim().TrimStart('@');
            int? idEncontrado = null;

            if (int.TryParse(limpo, out var idNum) && mem.Usuarios.ContainsKey(idNum))
            {
                idEncontrado = idNum;
            }
            else
            {
                foreach (var par in mem.Usuarios)
                {
                    var compacto = new string(
                        par.Value.Nome.Where(char.IsLetterOrDigit).ToArray()
                    ).ToLowerInvariant();
                    var comUnderline = par.Value.Nome.Trim().ToLowerInvariant().Replace(' ', '_');
                    if (
                        compacto == limpo.ToLowerInvariant()
                        || comUnderline == limpo.ToLowerInvariant()
                    )
                    {
                        idEncontrado = par.Key;
                        break;
                    }
                }
            }

            if (!idEncontrado.HasValue)
            {
                return null;
            }

            var u = mem.Usuarios[idEncontrado.Value];
            var seguidores = await ListarSeguidoresAsync(idEncontrado.Value, ct);
            var seguindo = await ListarSeguindoAsync(idEncontrado.Value, ct);

            return new PerfilPublicoBaseRespostDto
            {
                IdUsuario = idEncontrado.Value,
                Nome = u.Nome,
                FotoPerfil = u.FotoPerfil,
                BiografiaGamer = u.Bio,
                SeguindoAtualmente =
                    idUsuarioVisitante.HasValue
                    && seguidores.Any(s => s.IdUsuario == idUsuarioVisitante.Value),
                Seguidores = seguidores,
                Seguindo = seguindo,
            };
        }
    }

    private sealed class FakeModeracaoService(EstadoMemoriaPerfil mem) : IModeracaoFotoService
    {
        public Task<bool> FotoEhSeguraAsync(string? urlOuBase64) => Task.FromResult(mem.FotoSegura);
    }

    private sealed class FakeDiarioRepo(EstadoMemoriaPerfil mem) : IDiarioRepository
    {
        public Task<IReadOnlyList<RegistroDiarioRespostDto>> ListarPorUsuarioAsync(
            int idUsuario,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyList<RegistroDiarioRespostDto>>(
                mem.RegistrosDiario.Where(r => r.IdUsuario == idUsuario).ToList()
            );

        public Task<RegistroDiarioRespostDto?> ObterPorUsuarioEJogoAsync(
            int idUsuario,
            int idJogo,
            CancellationToken ct = default
        ) =>
            Task.FromResult(
                mem.RegistrosDiario.FirstOrDefault(r =>
                    r.IdUsuario == idUsuario && r.IdJogo == idJogo
                )
            );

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
            CancellationToken ct = default
        ) => throw new NotSupportedException();
    }

    private sealed class FakeEstanteRepo(EstadoMemoriaPerfil mem) : IEstanteRepository
    {
        public Task<FavoritosRespostDto?> ObterFavoritosPorUsuarioAsync(
            int idUsuario,
            CancellationToken ct = default
        ) => Task.FromResult(mem.Favoritos.GetValueOrDefault(idUsuario));

        public Task<PretendeJogarRespostDto?> ObterPretendeJogarPorUsuarioAsync(
            int idUsuario,
            CancellationToken ct = default
        ) => Task.FromResult(mem.PretendeJogar.GetValueOrDefault(idUsuario));

        public Task<FavoritosRespostDto> SalvarFavoritosAsync(
            SalvarFavoritosCommandDto command,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<PretendeJogarRespostDto> SalvarPretendeJogarAsync(
            SalvarPretendeJogarCommandDto command,
            CancellationToken ct = default
        ) => throw new NotSupportedException();
    }

    private sealed class FakeCatalogoRepo(EstadoMemoriaPerfil mem) : ICatalogoRepository
    {
        public Task<JogoCatalogoRespostDto?> ObterPorIdAsync(
            int idJogo,
            CancellationToken ct = default
        ) => Task.FromResult(mem.Jogos.FirstOrDefault(j => j.IdJogo == idJogo));

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ObterPorIdsAsync(
            IEnumerable<int> idsJogos,
            CancellationToken ct = default
        )
        {
            var set = idsJogos.ToHashSet();
            return Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>(
                mem.Jogos.Where(j => set.Contains(j.IdJogo)).ToList()
            );
        }

        public Task<JogoCatalogoRespostDto?> ObterPorSteamAppIdAsync(
            int steamAppId,
            CancellationToken ct = default
        ) => Task.FromResult(mem.Jogos.FirstOrDefault(j => j.SteamAppId == steamAppId));

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ObterPorSteamAppIdsAsync(
            IEnumerable<int> steamAppIds,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>([]);

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> BuscarCandidatosLocaisAsync(
            BuscarCandidatosLocaisCommandDto command,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>([]);

        public Task<IReadOnlyList<JogoCatalogoRespostDto>> ListarCatalogoLocalAsync(
            int limite = 60,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<JogoCatalogoRespostDto>>([]);

        public Task<JogoCatalogoRespostDto> SalvarOuAtualizarAsync(
            DetalhesJogoSteamDto detalhesSteam,
            CancellationToken ct = default
        ) => throw new NotSupportedException();
    }

    private sealed class FakePostRepo(EstadoMemoriaPerfil mem) : IPostRepository
    {
        public Task<PostDetalheRespostDto?> ObterPorIdAsync(
            int idPost,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) => Task.FromResult(mem.Posts.FirstOrDefault(p => p.IdPost == idPost));

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarRecentesAsync(
            int limite = 20,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<PostDetalheRespostDto>>(mem.Posts);

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarPorJogoAsync(
            int idJogo,
            string? ordenacao = null,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<PostDetalheRespostDto>>([]);

        public Task<IReadOnlyList<PostDetalheRespostDto>> ListarPorUsuarioAsync(
            int idUsuario,
            int? idUsuarioAtual = null,
            CancellationToken ct = default
        ) =>
            Task.FromResult<IReadOnlyList<PostDetalheRespostDto>>(
                mem.Posts.Where(p => p.IdUsuario == idUsuario).ToList()
            );

        public Task<(
            PostDetalheRespostDto Post,
            bool FoiCriadoNovo
        )> SalvarOuAtualizarDoUsuarioNoJogoAsync(
            SalvarPostCommandDto command,
            CancellationToken ct = default
        ) => throw new NotSupportedException();

        public Task<bool> RemoverComentarioAsync(
            int idComentario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(false);

        public Task<bool> ExcluirAsync(
            int idPost,
            int idUsuarioSolicitante,
            bool podeModerar = false,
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
        ) => Task.FromResult<IReadOnlyList<ComentarioRespostDto>>([]);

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
            Task.FromResult<IReadOnlyList<FaixaDistribuicaoFogueirasDto>>([]);
    }

    private static UsuarioPerfilService CriarService(EstadoMemoriaPerfil mem) =>
        new(
            new FakeUsuarioPerfilRepo(mem),
            new FakeDiarioRepo(mem),
            new FakeEstanteRepo(mem),
            new FakeCatalogoRepo(mem),
            new FakePostRepo(mem),
            new FakeModeracaoService(mem)
        );

    [Fact]
    public async Task AtualizarMinhaFotoAsync_DevePersistirBinarioPngEServirBytesDoBanco()
    {
        var mem = new EstadoMemoriaPerfil();
        var service = CriarService(mem);
        var assinaturaPng = new byte[]
        {
            0x89,
            0x50,
            0x4E,
            0x47,
            0x0D,
            0x0A,
            0x1A,
            0x0A,
            0x01,
            0x02,
        };

        var salvo = await service.AtualizarMinhaFotoAsync(
            1,
            new UploadFotoPerfilRequestDto { Dados = assinaturaPng, ContentType = "image/png" }
        );

        Assert.StartsWith("/api/v1/usuarios/1/foto?v=", salvo.FotoPerfil);

        var binario = await service.ObterFotoPerfilBinariaAsync(1);
        Assert.NotNull(binario);
        Assert.Equal("image/png", binario.ContentType);
        Assert.Equal(assinaturaPng, binario.Dados);

        await service.RemoverMinhaFotoAsync(1);
        Assert.Null(await service.ObterFotoPerfilBinariaAsync(1));
    }

    [Fact]
    public async Task AtualizarMinhaFotoAsync_DeveRejeitarArquivoComAssinaturaInvalidaOuImproprio()
    {
        var mem = new EstadoMemoriaPerfil();
        var service = CriarService(mem);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.AtualizarMinhaFotoAsync(
                1,
                new UploadFotoPerfilRequestDto
                {
                    Dados = [0x00, 0x11, 0x22, 0x33],
                    ContentType = "image/png",
                }
            )
        );

        mem.FotoSegura = false;
        var assinaturaJpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        await Assert.ThrowsAsync<ValidationException>(() =>
            service.AtualizarMinhaFotoAsync(
                1,
                new UploadFotoPerfilRequestDto
                {
                    Dados = assinaturaJpeg,
                    ContentType = "image/jpeg",
                }
            )
        );
    }

    [Fact]
    public async Task SeguirEDeixarDeSeguir_DeveAtualizarConexoesEPerfilPublicoPorHandle()
    {
        var mem = new EstadoMemoriaPerfil();
        mem.Jogos.Add(
            new JogoCatalogoRespostDto
            {
                IdJogo = 10,
                SteamAppId = 1245620,
                Nome = "Elden Ring",
                Descricao = "RPG de ação",
                Imagem = "https://steam/1245620.jpg",
                Desenvolvedora = "FromSoftware",
                Publicadora = "Bandai Namco",
                AnoLancamento = 2022,
                Generos = [Generos.Rpg],
            }
        );
        mem.Favoritos[1] = new FavoritosRespostDto
        {
            IdCatalogo = 1,
            IdUsuario = 1,
            Jogos = [10],
            ExibirNoTopoPerfil = true,
            DataAtualizacao = DateTime.UtcNow,
        };
        mem.RegistrosDiario.Add(
            new RegistroDiarioRespostDto
            {
                IdRegistroDiario = 1,
                IdUsuario = 1,
                IdJogo = 10,
                SteamAppId = 1245620,
                NomeJogo = "Elden Ring",
                ImagemJogo = "https://steam/1245620.jpg",
                AnoLancamentoJogo = 2022,
                DesenvolvedoraJogo = "FromSoftware",
                GenerosJogo = [Generos.Rpg],
                Jogado = true,
                Favorito = true,
                Status = StatusJornada.Zerado,
                NotaFogueiras = 5.0,
                Tags = [],
                DataAtualizacao = DateTime.UtcNow,
            }
        );

        var service = CriarService(mem);

        await Assert.ThrowsAsync<ValidationException>(() => service.SeguirAsync(1, 1));

        var resultadoSeguir = await service.SeguirAsync(2, 1);
        Assert.True(resultadoSeguir.Seguindo);
        Assert.Equal(1, resultadoSeguir.QuantidadeSeguidores);

        var perfilPublico = await service.ObterPerfilPublicoAsync(
            "@bruno_diniz",
            idUsuarioVisitante: 2
        );
        Assert.Equal(1, perfilPublico.Id);
        Assert.Equal("Bruno Diniz", perfilPublico.Nome);
        Assert.True(perfilPublico.SeguindoAtualmente);
        Assert.Equal(1, perfilPublico.QuantidadeSeguidores);
        Assert.Equal(1, perfilPublico.TotalJogos);
        Assert.Equal(1, perfilPublico.TotalAvaliacoes);
        Assert.Equal(5.0, perfilPublico.MediaFogueirasUsuario);
        Assert.Equal(1, perfilPublico.DistribuicaoNotas[5]);
        Assert.Single(perfilPublico.Favoritos);

        var resultadoDeixar = await service.DeixarDeSeguirAsync(2, 1);
        Assert.False(resultadoDeixar.Seguindo);
        Assert.Equal(0, resultadoDeixar.QuantidadeSeguidores);
    }

    private sealed class SpyNotificacaoService : INotificacaoService
    {
        public List<(int IdSeguido, int IdSeguidor)> NovosSeguidores { get; } = [];

        public Task NotificarNovoSeguidorAsync(
            int idUsuarioSeguido,
            int idUsuarioSeguidor,
            CancellationToken cancellationToken = default
        )
        {
            NovosSeguidores.Add((idUsuarioSeguido, idUsuarioSeguidor));
            return Task.CompletedTask;
        }

        public Task<ResumoNotificacoesResponseDto> ObterMinhasNotificacoesAsync(
            int idUsuario,
            bool apenasNaoLidas = false,
            int limite = 30,
            bool incluirPromocoes = true,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<ContadorNotificacoesResponseDto> ContarNaoLidasAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<NotificacaoResponseDto> MarcarComoLidaAsync(
            int idNotificacao,
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<MarcarTodasLidasResponseDto> MarcarTodasComoLidasAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task ExcluirAsync(
            int idNotificacao,
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task NotificarCurtidaPostAsync(
            int idUsuarioAutorPost,
            int idUsuarioQueCurtiu,
            int idPost,
            string? tituloPost,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;

        public Task NotificarComentarioPostAsync(
            int idUsuarioAutorPost,
            int idUsuarioQueComentou,
            int idPost,
            string? nomeAutorComentario,
            string? tituloPost,
            string trechoComentario,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;

        public Task NotificarCurtidaComentarioAsync(
            int idUsuarioAutorComentario,
            int idUsuarioQueCurtiu,
            int idPost,
            int idComentario,
            string? trechoComentario,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;

        public Task NotificarNovaSolicitacaoModeradorAsync(
            int idSolicitacao,
            int idUsuarioSolicitante,
            string? nomeSolicitante,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;

        public Task NotificarStatusSolicitacaoModeradorAsync(
            int idSolicitacao,
            int idUsuarioSolicitante,
            int idAvaliador,
            string? nomeAvaliador,
            StatusSolicitacaoModerador novoStatus,
            string? motivoRecusa = null,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;

        public Task NotificarRebaixamentoModeradorAsync(
            int idUsuarioAlvo,
            int idAdmin,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;

        public Task NotificarSpoilerAlteradoPostAsync(
            int idUsuarioAutorPost,
            int idAvaliador,
            int idPost,
            string? tituloPost,
            bool temSpoiler,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;
    }

    [Fact]
    public async Task SeguirAsync_DeveNotificarSeguidoApenasQuandoRelacaoForNova()
    {
        var mem = new EstadoMemoriaPerfil();
        var spy = new SpyNotificacaoService();
        var service = new UsuarioPerfilService(
            new FakeUsuarioPerfilRepo(mem),
            new FakeDiarioRepo(mem),
            new FakeEstanteRepo(mem),
            new FakeCatalogoRepo(mem),
            new FakePostRepo(mem),
            new FakeModeracaoService(mem),
            spy
        );

        await service.SeguirAsync(2, 1);
        await service.SeguirAsync(2, 1);

        var notificacao = Assert.Single(spy.NovosSeguidores);
        Assert.Equal((1, 2), notificacao);

        await service.DeixarDeSeguirAsync(2, 1);
        Assert.Single(spy.NovosSeguidores);
    }
}
