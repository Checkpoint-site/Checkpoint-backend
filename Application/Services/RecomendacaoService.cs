using Application.Dtos.Catalogo.Responses;
using Application.Dtos.Recomendacao.Responses;
using Application.Interfaces;
using Application.Mappers;
using Application.Strategies.Algoritmos;
using Application.Utils;
using Domain.Dtos.Catalogo.Respost;
using Domain.Dtos.Loggers.Respost;
using Domain.Dtos.Recomendacao.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;

namespace Application.Services;

public class RecomendacaoService(
    IRecomendacaoRepository recomendacaoRepository,
    ICatalogoRepository catalogoRepository,
    IEngajamentoLoggerRepository loggerRepository,
    ICatalogoCacheService cacheService
) : IRecomendacaoService
{
    public const string ChaveCacheInteracoes = "recomendacao:interacoes:v1";
    private static readonly TimeSpan TtlCacheInteracoes = TimeSpan.FromMinutes(10);
    private const int PercentualMinimoJogadorCompativel = 25;
    private const int CandidatosConteudo = 200;

    public async Task<RecomendacoesParaVoceResponseDto> ObterParaVoceAsync(
        int idUsuario,
        int limite = 20,
        CancellationToken cancellationToken = default
    )
    {
        ValidarLimite(limite, 50);

        var (motor, pesosUsuario) = await MontarMotorComUsuarioAsync(idUsuario, cancellationToken);
        if (pesosUsuario.Count == 0)
        {
            return new RecomendacoesParaVoceResponseDto { Origem = "sem-historico", Itens = [] };
        }

        var colaborativos = motor.RecomendarParaUsuario(pesosUsuario, limite * 2);
        var maximoPorMotivo = Math.Max(2, (int)Math.Ceiling(limite / 3.0));
        var colaborativosDiversos = colaborativos
            .GroupBy(r => r.IdJogoMotivo)
            .SelectMany(g => g.Take(maximoPorMotivo))
            .OrderByDescending(r => r.Pontuacao)
            .Take(limite)
            .ToList();

        var idsNecessarios = colaborativosDiversos
            .SelectMany(r => new[] { r.IdJogo, r.IdJogoMotivo })
            .Concat(pesosUsuario.Keys)
            .Distinct()
            .ToList();

        var jogosConhecidos = (
            await catalogoRepository.ObterPorIdsAsync(idsNecessarios, cancellationToken)
        ).ToDictionary(j => j.IdJogo);

        var itens = new List<(JogoCatalogoRespostDto Jogo, double Pontuacao, string Motivo)>();
        var maiorColaborativa =
            colaborativosDiversos.Count > 0 ? colaborativosDiversos.Max(r => r.Pontuacao) : 1.0;

        foreach (var recomendacao in colaborativosDiversos)
        {
            if (!jogosConhecidos.TryGetValue(recomendacao.IdJogo, out var jogo))
            {
                continue;
            }

            var motivo = jogosConhecidos.TryGetValue(recomendacao.IdJogoMotivo, out var jogoMotivo)
                ? $"Porque você curtiu {jogoMotivo.Nome}"
                : "Jogadores com gosto parecido curtiram";

            // Normaliza para 0.5..1.0: colaborativos sempre ficam à frente dos de conteúdo.
            itens.Add((jogo, 0.5 + (0.5 * recomendacao.Pontuacao / maiorColaborativa), motivo));
        }

        var origem = itens.Count > 0 ? "colaborativo" : "conteudo";

        if (itens.Count < limite)
        {
            var jaIncluidos = itens
                .Select(i => i.Jogo.IdJogo)
                .Concat(pesosUsuario.Keys)
                .ToHashSet();
            var perfilGeneros = MontarPerfilGeneros(pesosUsuario, jogosConhecidos);
            var porConteudo = await RecomendarPorConteudoAsync(
                perfilGeneros,
                jaIncluidos,
                limite - itens.Count,
                cancellationToken
            );

            if (porConteudo.Count > 0 && itens.Count > 0)
            {
                origem = "hibrido";
            }

            itens.AddRange(porConteudo);
        }

        var loggers = await loggerRepository.ObterJogoLoggersPorJogosAsync(
            itens.Select(i => i.Jogo.IdJogo),
            cancellationToken
        );

        return new RecomendacoesParaVoceResponseDto
        {
            Origem = itens.Count > 0 ? origem : "sem-historico",
            Itens = itens
                .Select(i => MapearResumo(i.Jogo, i.Pontuacao * 100.0, i.Motivo, loggers))
                .ToList(),
        };
    }

    public async Task<JogosSimilaresResponseDto> ObterJogosSimilaresAsync(
        int steamAppId,
        int limite = 12,
        CancellationToken cancellationToken = default
    )
    {
        ValidarLimite(limite, 30);

        var jogoBase = await catalogoRepository.ObterPorSteamAppIdAsync(
            steamAppId,
            cancellationToken
        );
        if (jogoBase is null)
        {
            return new JogosSimilaresResponseDto { SteamAppId = steamAppId, Itens = [] };
        }

        var motor = new MotorFiltragemColaborativa(
            await ObterInteracoesGlobaisAsync(cancellationToken)
        );
        var similares = motor.ObterJogosSimilares(jogoBase.IdJogo, limite);
        if (similares.Count == 0)
        {
            return new JogosSimilaresResponseDto { SteamAppId = steamAppId, Itens = [] };
        }

        var jogos = (
            await catalogoRepository.ObterPorIdsAsync(
                similares.Select(s => s.IdJogo),
                cancellationToken
            )
        ).ToDictionary(j => j.IdJogo);
        var loggers = await loggerRepository.ObterJogoLoggersPorJogosAsync(
            jogos.Keys,
            cancellationToken
        );

        var itens = similares
            .Where(s => jogos.ContainsKey(s.IdJogo))
            .Select(s =>
            {
                var motivo =
                    s.UsuariosEmComum == 1
                        ? $"1 jogador de {jogoBase.Nome} também curtiu"
                        : $"{s.UsuariosEmComum} jogadores de {jogoBase.Nome} também curtiram";
                return MapearResumo(jogos[s.IdJogo], s.Similaridade * 100.0, motivo, loggers);
            })
            .ToList();

        return new JogosSimilaresResponseDto { SteamAppId = steamAppId, Itens = itens };
    }

    public async Task<IReadOnlyList<JogadorCompativelResponseDto>> ObterJogadoresCompativeisAsync(
        int idUsuario,
        int limite = 10,
        CancellationToken cancellationToken = default
    )
    {
        ValidarLimite(limite, 30);

        var (motor, pesosUsuario) = await MontarMotorComUsuarioAsync(idUsuario, cancellationToken);
        if (pesosUsuario.Count == 0)
        {
            return [];
        }

        var seguindo = (
            await recomendacaoRepository.ListarIdsSeguindoAsync(idUsuario, cancellationToken)
        ).ToHashSet();
        var compativeis = motor.ObterUsuariosCompativeis(
            idUsuario,
            pesosUsuario,
            seguindo,
            limite,
            PercentualMinimoJogadorCompativel
        );
        if (compativeis.Count == 0)
        {
            return [];
        }

        var usuarios = (
            await recomendacaoRepository.ObterUsuariosPorIdsAsync(
                compativeis.Select(c => c.IdUsuario),
                cancellationToken
            )
        ).ToDictionary(u => u.IdUsuario);
        var jogosEmComum = await ObterJogosEmComumAsync(
            compativeis.SelectMany(c => c.IdsJogosEmComum.Take(3)),
            cancellationToken
        );

        return compativeis
            .Where(c => usuarios.ContainsKey(c.IdUsuario))
            .Select(c =>
            {
                var usuario = usuarios[c.IdUsuario];
                return new JogadorCompativelResponseDto
                {
                    IdUsuario = usuario.IdUsuario,
                    Codigo = usuario.CodigoPublico,
                    NomeUsuario = usuario.Nome,
                    FotoPerfil = usuario.FotoPerfil,
                    Compatibilidade = c.Percentual,
                    Rotulo = ObterRotuloCompatibilidade(c.Percentual, c.TotalJogosEmComum),
                    TotalJogosEmComum = c.TotalJogosEmComum,
                    JogosEmComum = c
                        .IdsJogosEmComum.Take(3)
                        .Where(jogosEmComum.ContainsKey)
                        .Select(id => jogosEmComum[id])
                        .ToList(),
                };
            })
            .ToList();
    }

    public async Task<CompatibilidadeJogadorResponseDto> ObterCompatibilidadeAsync(
        int idUsuario,
        int idOutroUsuario,
        CancellationToken cancellationToken = default
    )
    {
        if (idOutroUsuario <= 0)
        {
            throw new ValidationException(
                "O identificador do jogador deve ser um número positivo."
            );
        }

        if (idUsuario == idOutroUsuario)
        {
            throw new ValidationException(
                "Não é possível calcular a compatibilidade com o próprio perfil."
            );
        }

        var pesosA = CalcularPesos(
            await recomendacaoRepository.ListarInteracoesUsuarioAsync(idUsuario, cancellationToken)
        );
        var pesosB = CalcularPesos(
            await recomendacaoRepository.ListarInteracoesUsuarioAsync(
                idOutroUsuario,
                cancellationToken
            )
        );

        var resultado = MotorFiltragemColaborativa.CalcularCompatibilidade(
            idOutroUsuario,
            pesosA,
            pesosB
        );
        var jogosEmComum = await ObterJogosEmComumAsync(
            resultado.IdsJogosEmComum.Take(6),
            cancellationToken
        );

        return new CompatibilidadeJogadorResponseDto
        {
            IdUsuario = idOutroUsuario,
            Compatibilidade = resultado.Percentual,
            Rotulo = ObterRotuloCompatibilidade(resultado.Percentual, resultado.TotalJogosEmComum),
            TotalJogosEmComum = resultado.TotalJogosEmComum,
            JogosEmComum = resultado
                .IdsJogosEmComum.Take(6)
                .Where(jogosEmComum.ContainsKey)
                .Select(id => jogosEmComum[id])
                .ToList(),
        };
    }

    public async Task<IReadOnlyDictionary<int, int>> ObterMapaCompatibilidadeAsync(
        int idUsuario,
        IEnumerable<int> idsOutrosUsuarios,
        CancellationToken cancellationToken = default
    )
    {
        var (motor, pesosUsuario) = await MontarMotorComUsuarioAsync(idUsuario, cancellationToken);
        var mapa = new Dictionary<int, int>();
        if (pesosUsuario.Count == 0)
        {
            return mapa;
        }

        foreach (var idOutro in idsOutrosUsuarios.Distinct().Where(id => id != idUsuario))
        {
            var resultado = MotorFiltragemColaborativa.CalcularCompatibilidade(
                idOutro,
                pesosUsuario,
                motor.ObterPesosUsuario(idOutro)
            );
            mapa[idOutro] = resultado.Percentual;
        }

        return mapa;
    }

    public static string ObterRotuloCompatibilidade(int percentual, int totalJogosEmComum)
    {
        if (totalJogosEmComum == 0)
        {
            return "Ainda sem jogos em comum";
        }

        if (totalJogosEmComum < 3)
        {
            return percentual >= 25 ? "Começando a ter jogos em comum" : "Poucos jogos em comum";
        }

        return percentual switch
        {
            >= 80 => "Almas gêmeas na Fogueira",
            >= 60 => "Gostos muito parecidos",
            >= 40 => "Alguns gostos em comum",
            _ => "Gostos bem diferentes",
        };
    }

    private async Task<(
        MotorFiltragemColaborativa Motor,
        IReadOnlyDictionary<int, double> PesosUsuario
    )> MontarMotorComUsuarioAsync(int idUsuario, CancellationToken cancellationToken)
    {
        // Interações globais vêm do cache (até 10 min); as do próprio usuário são sempre frescas,
        // para a recomendação reagir na hora ao que ele acabou de registrar.
        var globais = await ObterInteracoesGlobaisAsync(cancellationToken);
        var doUsuario = await recomendacaoRepository.ListarInteracoesUsuarioAsync(
            idUsuario,
            cancellationToken
        );

        var mescladas = globais.Where(i => i.IdUsuario != idUsuario).Concat(doUsuario);
        var motor = new MotorFiltragemColaborativa(mescladas);
        return (motor, motor.ObterPesosUsuario(idUsuario));
    }

    private async Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ObterInteracoesGlobaisAsync(
        CancellationToken cancellationToken
    )
    {
        try
        {
            var emCache = await cacheService.ObterAsync<List<InteracaoUsuarioJogoRespostDto>>(
                ChaveCacheInteracoes,
                cancellationToken
            );
            if (emCache is not null)
            {
                return emCache;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Cache indisponível: segue para o banco.
        }

        var interacoes = (
            await recomendacaoRepository.ListarInteracoesAsync(cancellationToken)
        ).ToList();

        try
        {
            await cacheService.SalvarAsync(
                ChaveCacheInteracoes,
                interacoes,
                TtlCacheInteracoes,
                cancellationToken
            );
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Ignora falha de escrita no cache.
        }

        return interacoes;
    }

    private static IReadOnlyDictionary<int, double> CalcularPesos(
        IReadOnlyList<InteracaoUsuarioJogoRespostDto> interacoes
    )
    {
        var media = PesoInteracaoUtil.CalcularMediaNotas(interacoes);
        return interacoes
            .Select(i => (i.IdJogo, Peso: PesoInteracaoUtil.Calcular(i, media)))
            .Where(x => Math.Abs(x.Peso) >= 0.01)
            .GroupBy(x => x.IdJogo)
            .ToDictionary(g => g.Key, g => g.Last().Peso);
    }

    private static Dictionary<Generos, double> MontarPerfilGeneros(
        IReadOnlyDictionary<int, double> pesosUsuario,
        IReadOnlyDictionary<int, JogoCatalogoRespostDto> jogos
    )
    {
        var perfil = new Dictionary<Generos, double>();
        foreach (var (idJogo, peso) in pesosUsuario)
        {
            if (!jogos.TryGetValue(idJogo, out var jogo) || jogo.Generos.Count == 0)
            {
                continue;
            }

            // Divide o peso entre os gêneros do jogo para jogos "multi-gênero" não inflarem o perfil.
            var parcela = peso / jogo.Generos.Count;
            foreach (var genero in jogo.Generos)
            {
                perfil[genero] = perfil.GetValueOrDefault(genero) + parcela;
            }
        }

        return perfil.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    private async Task<
        IReadOnlyList<(JogoCatalogoRespostDto Jogo, double Pontuacao, string Motivo)>
    > RecomendarPorConteudoAsync(
        IReadOnlyDictionary<Generos, double> perfilGeneros,
        IReadOnlySet<int> idsIgnorados,
        int quantidade,
        CancellationToken cancellationToken
    )
    {
        if (perfilGeneros.Count == 0 || quantidade <= 0)
        {
            return [];
        }

        var maiorAfinidade = perfilGeneros.Values.Max();
        var candidatos = (
            await catalogoRepository.ListarCatalogoLocalAsync(CandidatosConteudo, cancellationToken)
        )
            .Where(j => !idsIgnorados.Contains(j.IdJogo) && j.Generos.Count > 0)
            .ToList();

        if (candidatos.Count == 0)
        {
            return [];
        }

        var loggers = await loggerRepository.ObterJogoLoggersPorJogosAsync(
            candidatos.Select(c => c.IdJogo),
            cancellationToken
        );
        var contexto = new ContextoCuradoria { JogoLoggersPorJogo = loggers };

        return candidatos
            .Select(jogo =>
            {
                var afinidades = jogo
                    .Generos.Select(g =>
                        (Genero: g, Valor: perfilGeneros.GetValueOrDefault(g) / maiorAfinidade)
                    )
                    .ToList();
                var afinidadeMedia = afinidades.Average(a => a.Valor);
                var generoPrincipal = afinidades.OrderByDescending(a => a.Valor).First();
                var qualidade = contexto.CalcularMediaBayesianaJogo(jogo.IdJogo) / 5.0;
                var critica = (jogo.NotaMetacritic ?? 70) / 100.0;
                var pontuacao = (afinidadeMedia * 0.65) + (qualidade * 0.2) + (critica * 0.15);
                return (
                    Jogo: jogo,
                    Pontuacao: pontuacao * 0.5,
                    Afinidade: afinidadeMedia,
                    generoPrincipal.Genero
                );
            })
            .Where(x => x.Afinidade > 0)
            .OrderByDescending(x => x.Pontuacao)
            .ThenBy(x => x.Jogo.Nome)
            .Take(quantidade)
            .Select(x =>
                (x.Jogo, x.Pontuacao, $"Porque você curte {GeneroExibicaoUtil.Nome(x.Genero)}")
            )
            .ToList();
    }

    private async Task<IReadOnlyDictionary<int, JogoEmComumResponseDto>> ObterJogosEmComumAsync(
        IEnumerable<int> idsJogos,
        CancellationToken cancellationToken
    )
    {
        var ids = idsJogos.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, JogoEmComumResponseDto>();
        }

        var jogos = await catalogoRepository.ObterPorIdsAsync(ids, cancellationToken);
        return jogos.ToDictionary(
            j => j.IdJogo,
            j => new JogoEmComumResponseDto
            {
                SteamAppId = j.SteamAppId,
                Nome = j.Nome,
                Imagem = j.Imagem,
            }
        );
    }

    private static JogoResumoResponseDto MapearResumo(
        JogoCatalogoRespostDto jogo,
        double pontuacao,
        string motivo,
        IReadOnlyDictionary<int, JogoLoggerRespostDto> loggers
    )
    {
        loggers.TryGetValue(jogo.IdJogo, out var logger);
        var media = ContextoCuradoria.CalcularMediaFogueiras(logger);
        var total = logger is { TotalAvaliacoes: > 0 }
            ? (int)logger.TotalAvaliacoes
            : jogo.TotalAvaliacoes;

        return CatalogoMapper.ToResumoResponse(
            jogo,
            pontuacao,
            media,
            oferta: null,
            totalAvaliacoesOverride: total
        ) with
        {
            MotivoRecomendacao = motivo,
        };
    }

    private static void ValidarLimite(int limite, int maximo)
    {
        if (limite <= 0 || limite > maximo)
        {
            throw new ValidationException($"O limite deve estar entre 1 e {maximo}.");
        }
    }
}
