using Application.Dtos.Usuarios.Requests;
using Application.Dtos.Usuarios.Responses;
using Application.Interfaces;
using Application.Mappers;
using Application.Utils;
using Application.Utils.Token;
using Domain.Dtos.Usuarios.Commands;
using Domain.Dtos.Usuarios.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;

namespace Application.Services;

public class UsuarioPerfilService(
    IUsuarioPerfilRepository usuarioPerfilRepository,
    IDiarioRepository diarioRepository,
    IEstanteRepository estanteRepository,
    ICatalogoRepository catalogoRepository,
    IPostRepository postRepository,
    IModeracaoFotoService moderacaoFotoService,
    INotificacaoService? notificacaoService = null
) : IUsuarioPerfilService
{
    private const int TamanhoMaximoFotoBytes = 10 * 1024 * 1024; // 10 MB

    public async Task<MeuPerfilResponseDto> ObterMeuPerfilAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var perfil = await usuarioPerfilRepository.ObterMeuPerfilAsync(idUsuario, cancellationToken)
            ?? throw new NotFoundException("Usuário autenticado não encontrado.");

        return MapearMeuPerfil(perfil, tokenAtualizado: null);
    }

    public async Task<MeuPerfilResponseDto> AtualizarMeuPerfilAsync(
        int idUsuario,
        AtualizarMeuPerfilRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var nomeLimpo = request.Nome?.Trim() ?? string.Empty;
        if (nomeLimpo.Length < 2 || nomeLimpo.Length > 100)
        {
            throw new ValidationException("O nome de exibição deve ter entre 2 e 100 caracteres.");
        }

        var bioLimpa = request.BiografiaGamer?.Trim();
        if (bioLimpa is { Length: > 500 })
        {
            throw new ValidationException("A biografia gamer deve ter no máximo 500 caracteres.");
        }

        var atualizado = await usuarioPerfilRepository.AtualizarMeuPerfilAsync(
            new AtualizarPerfilUsuarioCommandDto
            {
                IdUsuario = idUsuario,
                Nome = nomeLimpo,
                BiografiaGamer = bioLimpa,
            },
            cancellationToken
        );

        string? tokenNovo = null;
        try
        {
            tokenNovo = Token.GerarToken(
                atualizado.IdUsuario,
                atualizado.Email,
                atualizado.TipoPerfil.ToString(),
                nome: atualizado.Nome
            );
        }
        catch (InvalidOperationException)
        {
            // Ambiente de teste unitário sem chave JWT configurada
        }

        return MapearMeuPerfil(atualizado, tokenNovo);
    }

    public async Task<AtualizarFotoPerfilResponseDto> AtualizarMinhaFotoAsync(
        int idUsuario,
        UploadFotoPerfilRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        if (request.Dados is null || request.Dados.Length == 0)
        {
            throw new ValidationException(
                "Envie um arquivo de imagem válido para a foto de perfil."
            );
        }

        if (request.Dados.Length > TamanhoMaximoFotoBytes)
        {
            throw new ValidationException("A foto de perfil deve ter no máximo 10 MB.");
        }

        var mimeReal = DetectarMimeTypePorAssinatura(request.Dados)
            ?? throw new ValidationException(
                "Formato de imagem inválido. Envie um arquivo PNG, JPG, WEBP ou GIF."
            );

        var dataUrlParaModeracao =
            $"data:{mimeReal};base64,{Convert.ToBase64String(request.Dados)}";
        var fotoSegura = await moderacaoFotoService.FotoEhSeguraAsync(dataUrlParaModeracao);
        if (!fotoSegura)
        {
            throw new ValidationException(
                "A foto de perfil contém conteúdo impróprio ou ofensivo."
            );
        }

        var rotaFoto = await usuarioPerfilRepository.SalvarFotoPerfilAsync(
            new SalvarFotoPerfilCommandDto
            {
                IdUsuario = idUsuario,
                Dados = request.Dados,
                ContentType = mimeReal,
            },
            cancellationToken
        );

        return new AtualizarFotoPerfilResponseDto { FotoPerfil = rotaFoto };
    }

    public async Task RemoverMinhaFotoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        await usuarioPerfilRepository.RemoverFotoPerfilAsync(idUsuario, cancellationToken);
    }

    public async Task<FotoBinariaUsuarioRespostDto?> ObterFotoPerfilBinariaAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuario <= 0)
        {
            return null;
        }

        return await usuarioPerfilRepository.ObterFotoPerfilBinariaAsync(
            idUsuario,
            cancellationToken
        );
    }

    public async Task<IReadOnlyList<UsuarioResumoConexaoResponseDto>> ListarSeguidoresAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var itens = await usuarioPerfilRepository.ListarSeguidoresAsync(
            idUsuario,
            cancellationToken
        );
        return itens.Select(MapearConexao).ToList();
    }

    public async Task<IReadOnlyList<UsuarioResumoConexaoResponseDto>> ListarSeguindoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var itens = await usuarioPerfilRepository.ListarSeguindoAsync(idUsuario, cancellationToken);
        return itens.Select(MapearConexao).ToList();
    }

    public async Task<ResultadoSeguirUsuarioResponseDto> SeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default
    )
    {
        if (idSeguido <= 0)
        {
            throw new ValidationException("Identificador do jogador inválido.");
        }

        var resultado = await usuarioPerfilRepository.SeguirAsync(
            idSeguidor,
            idSeguido,
            cancellationToken
        );

        if (resultado.NovaRelacaoCriada && notificacaoService is not null)
        {
            await notificacaoService.NotificarNovoSeguidorAsync(
                idSeguido,
                idSeguidor,
                cancellationToken
            );
        }

        return new ResultadoSeguirUsuarioResponseDto
        {
            IdAlvo = resultado.IdAlvo,
            Seguindo = resultado.Seguindo,
            QuantidadeSeguidores = resultado.QuantidadeSeguidores,
        };
    }

    public async Task<ResultadoSeguirUsuarioResponseDto> DeixarDeSeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default
    )
    {
        if (idSeguido <= 0)
        {
            throw new ValidationException("Identificador do jogador inválido.");
        }

        var resultado = await usuarioPerfilRepository.DeixarDeSeguirAsync(
            idSeguidor,
            idSeguido,
            cancellationToken
        );
        return new ResultadoSeguirUsuarioResponseDto
        {
            IdAlvo = resultado.IdAlvo,
            Seguindo = resultado.Seguindo,
            QuantidadeSeguidores = resultado.QuantidadeSeguidores,
        };
    }

    public async Task<PerfilPublicoUsuarioResponseDto> ObterPerfilPublicoAsync(
        string identificador,
        int? idUsuarioVisitante = null,
        CancellationToken cancellationToken = default
    )
    {
        var basePerfil = await usuarioPerfilRepository.ObterPerfilPublicoBaseAsync(
            identificador,
            idUsuarioVisitante,
            cancellationToken
        ) ?? throw new NotFoundException("Jogador não encontrado na Fogueira.");

        var idAlvo = basePerfil.IdUsuario;
        var registros = await diarioRepository.ListarPorUsuarioAsync(idAlvo, cancellationToken);
        var favoritosEstante = await estanteRepository.ObterFavoritosPorUsuarioAsync(
            idAlvo,
            cancellationToken
        );
        var pretendeEstante = await estanteRepository.ObterPretendeJogarPorUsuarioAsync(
            idAlvo,
            cancellationToken
        );
        var postsUsuario = await postRepository.ListarPorUsuarioAsync(
            idAlvo,
            idUsuarioVisitante,
            cancellationToken
        );

        var distribuicaoNotas = new Dictionary<int, int>
        {
            [1] = 0,
            [2] = 0,
            [3] = 0,
            [4] = 0,
            [5] = 0,
        };

        var anoAtual = DateTime.UtcNow.Year;
        int totalJogos = 0;
        int jogosFinalizadosAno = 0;
        int totalAvaliacoes = 0;
        double somaNotas = 0.0;

        foreach (var reg in registros)
        {
            var contouComoJogado =
                reg.Jogado
                || reg.Status is StatusJornada.Zerado or StatusJornada.Jogando
                || (reg.NotaFogueiras.HasValue && reg.NotaFogueiras.Value > 0);

            if (contouComoJogado)
            {
                totalJogos += 1;
            }

            if (
                (reg.Jogado || reg.Status == StatusJornada.Zerado)
                && reg.DataAtualizacao.Year == anoAtual
            )
            {
                jogosFinalizadosAno += 1;
            }

            if (reg.NotaFogueiras.HasValue && reg.NotaFogueiras.Value > 0)
            {
                totalAvaliacoes += 1;
                somaNotas += reg.NotaFogueiras.Value;
                var faixa = Math.Clamp(
                    (int)Math.Round(reg.NotaFogueiras.Value, MidpointRounding.AwayFromZero),
                    1,
                    5
                );
                distribuicaoNotas[faixa] += 1;
            }
        }

        var mediaFogueiras = totalAvaliacoes > 0 ? Math.Round(somaNotas / totalAvaliacoes, 1) : 0.0;

        var favoritosLista = new List<JogoFavoritoPublicoResponseDto>();
        if (favoritosEstante is { ExibirNoTopoPerfil: true, Jogos.Count: > 0 })
        {
            var jogosFav = await catalogoRepository.ObterPorIdsAsync(
                favoritosEstante.Jogos,
                cancellationToken
            );
            var mapaFav = jogosFav.ToDictionary(j => j.IdJogo);

            foreach (var idJogo in favoritosEstante.Jogos)
            {
                if (mapaFav.TryGetValue(idJogo, out var j))
                {
                    favoritosLista.Add(
                        new JogoFavoritoPublicoResponseDto
                        {
                            IdJogo = j.IdJogo,
                            SteamAppId = j.SteamAppId,
                            Nome = j.Nome,
                            ImagemCapaUrl = j.Imagem,
                            GeneroPrincipal = j.Generos.Count > 0 ? j.Generos[0].ToString() : null,
                            AnoLancamento = j.AnoLancamento,
                            NotaMetacritic = j.NotaMetacritic,
                            Favorito = true,
                        }
                    );
                }
            }
        }

        var seguidoresMapeados = basePerfil.Seguidores.Select(MapearConexao).ToList();
        var seguindoMapeados = basePerfil.Seguindo.Select(MapearConexao).ToList();

        return new PerfilPublicoUsuarioResponseDto
        {
            Id = idAlvo,
            Nome = basePerfil.Nome,
            Handle = FormatadorComunidadeUtil.GerarHandle(basePerfil.Nome),
            Codigo = basePerfil.CodigoPublico,
            FotoPerfil = basePerfil.FotoPerfil,
            BiografiaGamer = basePerfil.BiografiaGamer ?? string.Empty,
            SeguindoAtualmente = basePerfil.SeguindoAtualmente,
            TipoPerfil = basePerfil.TipoPerfil.ToString(),
            QuantidadeSeguidores = seguidoresMapeados.Count,
            QuantidadeSeguindo = seguindoMapeados.Count,
            Seguidores = seguidoresMapeados,
            Seguindo = seguindoMapeados,
            TotalJogos = totalJogos,
            JogosFinalizadosAno = jogosFinalizadosAno,
            TotalAvaliacoes = totalAvaliacoes,
            TotalReviews = postsUsuario.Count,
            TotalPretendeJogar = pretendeEstante?.Jogos.Count ?? registros.Count(r => r.QueroJogar),
            MediaFogueirasUsuario = mediaFogueiras,
            DistribuicaoNotas = distribuicaoNotas,
            Favoritos = favoritosLista,
            AtividadeRecente = registros.Take(24).Select(PostMapper.ToRegistroResponse).ToList(),
            ReviewsPublicadas = postsUsuario.Select(PostMapper.ToPostResponse).ToList(),
        };
    }

    public static string? DetectarMimeTypePorAssinatura(ReadOnlySpan<byte> dados)
    {
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (
            dados.Length >= 8
            && dados[0] == 0x89
            && dados[1] == 0x50
            && dados[2] == 0x4E
            && dados[3] == 0x47
            && dados[4] == 0x0D
            && dados[5] == 0x0A
            && dados[6] == 0x1A
            && dados[7] == 0x0A
        )
        {
            return "image/png";
        }

        // JPEG: FF D8 FF
        if (dados.Length >= 3 && dados[0] == 0xFF && dados[1] == 0xD8 && dados[2] == 0xFF)
        {
            return "image/jpeg";
        }

        // GIF: GIF87a ou GIF89a
        if (
            dados.Length >= 6
            && dados[0] == 0x47
            && dados[1] == 0x49
            && dados[2] == 0x46
            && dados[3] == 0x38
            && (dados[4] == 0x37 || dados[4] == 0x39)
            && dados[5] == 0x61
        )
        {
            return "image/gif";
        }

        // WEBP: RIFF....WEBP
        if (
            dados.Length >= 12
            && dados[0] == 0x52
            && dados[1] == 0x49
            && dados[2] == 0x46
            && dados[3] == 0x46
            && dados[8] == 0x57
            && dados[9] == 0x45
            && dados[10] == 0x42
            && dados[11] == 0x50
        )
        {
            return "image/webp";
        }

        return null;
    }

    private static MeuPerfilResponseDto MapearMeuPerfil(
        PerfilProprioRespostDto dto,
        string? tokenAtualizado
    ) =>
        new()
        {
            Id = dto.IdUsuario,
            Nome = dto.Nome,
            Handle = FormatadorComunidadeUtil.GerarHandle(dto.Nome),
            Codigo = dto.CodigoPublico,
            Email = dto.Email,
            FotoPerfil = dto.FotoPerfil,
            BiografiaGamer = dto.BiografiaGamer ?? string.Empty,
            QuantidadeSeguidores = dto.QuantidadeSeguidores,
            QuantidadeSeguindo = dto.QuantidadeSeguindo,
            TokenAtualizado = tokenAtualizado,
        };

    private static UsuarioResumoConexaoResponseDto MapearConexao(UsuarioConexaoRespostDto dto) =>
        new()
        {
            Id = dto.IdUsuario,
            Nome = dto.Nome,
            Handle = FormatadorComunidadeUtil.GerarHandle(dto.Nome),
            Codigo = dto.CodigoPublico,
            FotoPerfil = dto.FotoPerfil,
        };
}
