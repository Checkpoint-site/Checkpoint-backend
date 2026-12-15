using Application.Dtos.Catalogo.Responses;
using Application.Dtos.Vitrine.Responses;
using Application.Interfaces;
using Application.Mappers;
using Application.Strategies.Algoritmos;
using Application.Utils;
using Domain.Dtos.Catalogo;
using Domain.Dtos.Catalogo.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;
using Domain.Regras;

namespace Application.Services;

public class VitrineService(
    ICatalogoRepository catalogoRepository,
    IPostRepository postRepository,
    IEngajamentoLoggerRepository loggerRepository,
    ISteamStoreService steamStoreService,
    ICatalogoCacheService cacheService,
    IAlgoritmoCuradoriaFactory algoritmoCuradoriaFactory,
    IRecomendacaoRepository? recomendacaoRepository = null,
    IRecomendacaoService? recomendacaoService = null
) : IVitrineService
{
    private const int MinimoJogosLocaisParaVitrineCompleta = 10;
    private const int MinimoJogosSecaoEmAlta = 3;
    private const int MinimoJogosSecaoParaVoce = 3;
    private const int QuantidadeReviewsFeed = 12;
    private const int CandidatosReviewsFeed = 40;
    private const double MeiaVidaFeedHoras = 48.0;

    private static readonly IReadOnlyDictionary<
        Generos,
        (string Slug, string Nome, string TituloSecao, string SubtituloSecao)
    > MetadadosGenero = new Dictionary<Generos, (string, string, string, string)>
    {
        [Generos.Rpg] = (
            "rpg",
            "RPG",
            "RPGs Inesquecíveis",
            "Mundos densos e escolhas que ficam na memória"
        ),
        [Generos.Acao] = (
            "acao",
            "Ação",
            "Ação & Adrenalina",
            "Combates intensos e ritmo eletrizante"
        ),
        [Generos.Aventura] = (
            "aventura",
            "Aventura",
            "Grandes Jornadas",
            "Exploração e histórias marcantes"
        ),
        [Generos.Indie] = (
            "indie",
            "Indie",
            "Indies que Marcaram",
            "Joias criativas feitas com alma"
        ),
        [Generos.Estrategia] = (
            "estrategia",
            "Estratégia",
            "Mentes Táticas",
            "Planejamento e decisões cirúrgicas"
        ),
        [Generos.Simulacao] = (
            "simulacao",
            "Simulação",
            "Mundos Vivos & Simulação",
            "Construa, gerencie e experimente no seu ritmo"
        ),
        [Generos.Corrida] = (
            "corrida",
            "Corrida",
            "Alta Velocidade",
            "Disputas acirradas em cada curva"
        ),
        [Generos.Esportes] = (
            "esportes",
            "Esportes",
            "Arena Competitiva",
            "Habilidade e espírito esportivo"
        ),
        [Generos.Casual] = (
            "casual",
            "Casual",
            "Para Relaxar na Fogueira",
            "Partidas leves e divertidas"
        ),
        [Generos.MassivoMultiplayer] = (
            "coop",
            "MMO & Co-op",
            "Jornadas Compartilhadas",
            "Aventuras online ao lado da comunidade"
        ),
    };

    public async Task<VitrineHomeResponseDto> ObterVitrineHomeAsync(
        int? idUsuarioAtual = null,
        CancellationToken cancellationToken = default
    )
    {
        var jogosLocais = (
            await catalogoRepository.ListarCatalogoLocalAsync(60, cancellationToken)
        ).ToList();

        var reviewsRecentes = await ObterFeedReviewsAsync(idUsuarioAtual, cancellationToken);

        if (jogosLocais.Count == 0)
        {
            return new VitrineHomeResponseDto
            {
                Destaques = [],
                GenerosDisponiveis =
                [
                    new GeneroVitrineResponseDto { Slug = "todos", Nome = "Todos" },
                ],
                Secoes =
                [
                    new SecaoVitrineResponseDto
                    {
                        Id = "reviews-comunidade",
                        Titulo = "Na Fogueira Agora",
                        Subtitulo = "O que a galera acabou de zerar e avaliar",
                        Tipo = "REVIEWS",
                        Reviews = reviewsRecentes,
                    },
                ],
            };
        }

        var idsJogos = jogosLocais.Select(j => j.IdJogo).Distinct().ToList();
        var jogoLoggers = await loggerRepository.ObterJogoLoggersPorJogosAsync(
            idsJogos,
            cancellationToken
        );
        var generoLoggers = await loggerRepository.ObterGeneroLoggersAsync(cancellationToken);

        var ofertas = new Dictionary<int, OfertaJogoSteamDto>();
        foreach (var jogo in jogosLocais)
        {
            var oferta = await cacheService.ObterAsync<OfertaJogoSteamDto>(
                CatalogoService.ObterChaveOferta(jogo.SteamAppId),
                cancellationToken
            );
            if (oferta is not null)
            {
                ofertas[jogo.SteamAppId] = oferta;
            }
        }

        var sinaisRecentes = await CarregarSinaisRecentesAsync(cancellationToken);

        var contexto = new ContextoCuradoria
        {
            JogoLoggersPorJogo = jogoLoggers,
            GeneroLoggers = generoLoggers.ToDictionary(g => g.Genero),
            OfertasPorSteamAppId = ofertas,
            CalorRecentePorJogo = sinaisRecentes.PorJogo,
            CalorRecentePorGenero = sinaisRecentes.ObterPorGenero(),
        };

        var algoritmoPopularidade = algoritmoCuradoriaFactory.Criar("popularidade");
        var candidatos = jogosLocais.Select(j => (Jogo: j, Afinidade: 1.0)).ToList();
        var ordenadosPrincipais = algoritmoPopularidade
            .Ordenar(candidatos, contexto)
            .Select(r =>
            {
                jogoLoggers.TryGetValue(r.Jogo.IdJogo, out var logger);
                var total = logger is { TotalAvaliacoes: > 0 }
                    ? (int)logger.TotalAvaliacoes
                    : r.Jogo.TotalAvaliacoes;
                return CatalogoMapper.ToResumoResponse(
                    r.Jogo,
                    r.PontuacaoCuradoria,
                    r.MediaFogueiras,
                    r.Oferta,
                    total
                );
            })
            .ToList();

        if (ordenadosPrincipais.Count < MinimoJogosLocaisParaVitrineCompleta)
        {
            var complemento = await ObterComplementoFallbackMemoriaAsync(
                ordenadosPrincipais.Select(j => j.SteamAppId).ToHashSet(),
                algoritmoPopularidade,
                contexto.GeneroLoggers,
                cancellationToken
            );

            ordenadosPrincipais.AddRange(complemento);
        }

        var secoesExtras = new List<SecaoVitrineResponseDto>();

        var secaoParaVoce = await MontarSecaoParaVoceAsync(idUsuarioAtual, cancellationToken);
        if (secaoParaVoce is not null)
        {
            secoesExtras.Add(secaoParaVoce);
        }

        var secaoEmAlta = MontarSecaoEmAlta(jogosLocais, contexto, jogoLoggers);
        if (secaoEmAlta is not null)
        {
            secoesExtras.Add(secaoEmAlta);
        }

        return MontarVitrineCompleta(
            ordenadosPrincipais,
            reviewsRecentes,
            contexto,
            tituloTop10: "Top 10 na Fogueira Hoje",
            subtituloTop10: "Os jogos mais registrados e avaliados pela comunidade",
            embaralharDesempateGeneros: false,
            secoesExtras: secoesExtras,
            subtituloReviews: idUsuarioAtual.HasValue
                ? "Quem você segue e jogadores com gosto parecido aparecem primeiro"
                : null
        );
    }

    public async Task<VitrineHomeResponseDto> ObterVitrineFallbackAsync(
        int limite = 24,
        string? algoritmo = null,
        int? idUsuarioAtual = null,
        CancellationToken cancellationToken = default
    )
    {
        if (limite <= 0 || limite > 60)
        {
            throw new ValidationException(
                "O limite da vitrine de fallback deve estar entre 1 e 60 jogos."
            );
        }

        var algoritmoEscolhido = algoritmoCuradoriaFactory.Criar(algoritmo);
        var generoLoggers = await loggerRepository.ObterGeneroLoggersAsync(cancellationToken);
        var mapaGeneros = generoLoggers.ToDictionary(g => g.Genero);

        var poolSteam = await ProvedorFallbackSteam.ObterPoolAsync(
            catalogoRepository,
            steamStoreService,
            cacheService,
            cancellationToken
        );

        var ofertas = new Dictionary<int, OfertaJogoSteamDto>();
        var candidatos = new List<(JogoCatalogoRespostDto Jogo, double PesoRelevancia)>();

        foreach (var item in poolSteam)
        {
            candidatos.Add((item.Jogo, item.PesoRelevanciaFonte));
            if (item.Oferta is not null)
            {
                ofertas[item.Jogo.SteamAppId] = item.Oferta;
            }
        }

        if (candidatos.Count == 0)
        {
            var locaisResilientes = await catalogoRepository.ListarCatalogoLocalAsync(
                limite,
                cancellationToken
            );
            candidatos.AddRange(locaisResilientes.Select(j => (j, 1.0)));
        }

        var idsLocaisPresentes = candidatos
            .Where(c => c.Jogo.IdJogo > 0)
            .Select(c => c.Jogo.IdJogo)
            .Distinct()
            .ToList();

        var jogoLoggers =
            idsLocaisPresentes.Count > 0
                ? await loggerRepository.ObterJogoLoggersPorJogosAsync(
                    idsLocaisPresentes,
                    cancellationToken
                )
                : new Dictionary<int, Domain.Dtos.Loggers.Respost.JogoLoggerRespostDto>();

        var contexto = new ContextoCuradoria
        {
            JogoLoggersPorJogo = jogoLoggers,
            GeneroLoggers = mapaGeneros,
            OfertasPorSteamAppId = ofertas,
        };

        var jogosOrdenados = ProvedorFallbackSteam
            .OrdenarComRelevanciaEAleatoriedade(candidatos, algoritmoEscolhido, contexto)
            .Take(limite)
            .ToList();

        var reviewsRecentes = await ObterFeedReviewsAsync(idUsuarioAtual, cancellationToken);

        return MontarVitrineCompleta(
            jogosOrdenados,
            reviewsRecentes,
            contexto,
            tituloTop10: "Descobertas em Alta",
            subtituloTop10: "Jogos relevantes selecionados dinamicamente na Steam enquanto o catálogo da Fogueira cresce",
            embaralharDesempateGeneros: true
        );
    }

    private async Task<IReadOnlyList<JogoResumoResponseDto>> ObterComplementoFallbackMemoriaAsync(
        HashSet<int> steamIdsJaIncluidos,
        AlgoritmoCuradoriaCatalogo algoritmo,
        IReadOnlyDictionary<
            Generos,
            Domain.Dtos.Loggers.Respost.GeneroLoggerRespostDto
        > generoLoggers,
        CancellationToken cancellationToken
    )
    {
        var pool = await ProvedorFallbackSteam.ObterPoolAsync(
            catalogoRepository,
            steamStoreService,
            cacheService,
            cancellationToken
        );

        var ineditos = pool.Where(p => !steamIdsJaIncluidos.Contains(p.Jogo.SteamAppId)).ToList();

        if (ineditos.Count == 0)
        {
            return [];
        }

        var ofertas = ineditos
            .Where(i => i.Oferta is not null)
            .ToDictionary(i => i.Jogo.SteamAppId, i => i.Oferta!);

        var contextoFallback = new ContextoCuradoria
        {
            GeneroLoggers = generoLoggers,
            OfertasPorSteamAppId = ofertas,
        };

        return ProvedorFallbackSteam.OrdenarComRelevanciaEAleatoriedade(
            ineditos.Select(i => (i.Jogo, i.PesoRelevanciaFonte)),
            algoritmo,
            contextoFallback
        );
    }

    private static VitrineHomeResponseDto MontarVitrineCompleta(
        IReadOnlyList<JogoResumoResponseDto> jogosOrdenados,
        IReadOnlyList<Application.Dtos.Posts.Responses.PostResponseDto> reviewsRecentes,
        ContextoCuradoria contexto,
        string tituloTop10,
        string subtituloTop10,
        bool embaralharDesempateGeneros,
        IReadOnlyList<SecaoVitrineResponseDto>? secoesExtras = null,
        string? subtituloReviews = null
    )
    {
        var destaquesComSinopse = jogosOrdenados
            .Where(j =>
                !string.IsNullOrWhiteSpace(j.Descricao)
                && !string.Equals(j.Descricao, j.Nome, StringComparison.OrdinalIgnoreCase)
            )
            .Take(5)
            .ToList();

        var destaques =
            destaquesComSinopse.Count >= 3
                ? destaquesComSinopse
                : jogosOrdenados.Take(Math.Min(5, jogosOrdenados.Count)).ToList();

        var top10 = jogosOrdenados.Take(10).ToList();
        var secoes = new List<SecaoVitrineResponseDto>();

        if (top10.Count > 0)
        {
            secoes.Add(
                new SecaoVitrineResponseDto
                {
                    Id = "top-10-fogueira",
                    Titulo = tituloTop10,
                    Subtitulo = subtituloTop10,
                    Tipo = "TOP_10",
                    Jogos = top10,
                }
            );
        }

        if (secoesExtras is not null)
        {
            secoes.AddRange(secoesExtras);
        }

        secoes.Add(
            new SecaoVitrineResponseDto
            {
                Id = "reviews-comunidade",
                Titulo = "Na Fogueira Agora",
                Subtitulo = subtituloReviews ?? "O que a galera acabou de zerar e avaliar",
                Tipo = "REVIEWS",
                Reviews = reviewsRecentes,
            }
        );

        // Diversidade: carrosséis de gênero priorizam jogos que ainda não apareceram no Top 10
        // nem em outro carrossel, e só repetem jogos para completar a fileira.
        var jaExibidos = top10.Select(j => j.SteamAppId).ToHashSet();

        var generosOrdenados = MetadadosGenero
            .Keys.Select(g =>
            {
                contexto.GeneroLoggers.TryGetValue(g, out var gl);
                var desempate = embaralharDesempateGeneros ? Random.Shared.NextDouble() : 0.0;
                return new
                {
                    Genero = g,
                    Forca = ContextoCuradoria.CalcularForcaGeneroLogger(gl),
                    Desempate = desempate,
                };
            })
            .OrderByDescending(x => x.Forca)
            .ThenByDescending(x => x.Desempate)
            .ThenBy(x => x.Genero)
            .Select(x => x.Genero)
            .ToList();

        var generosDisponiveis = new List<GeneroVitrineResponseDto>
        {
            new() { Slug = "todos", Nome = "Todos" },
        };

        foreach (var genero in generosOrdenados)
        {
            var meta = MetadadosGenero[genero];
            var nomeGeneroEnum = genero.ToString();
            var todosDoGenero = jogosOrdenados
                .Where(j => j.Generos.Contains(nomeGeneroEnum, StringComparer.OrdinalIgnoreCase))
                .ToList();
            var jogosDoGenero = todosDoGenero
                .Where(j => !jaExibidos.Contains(j.SteamAppId))
                .Concat(todosDoGenero.Where(j => jaExibidos.Contains(j.SteamAppId)))
                .Take(10)
                .ToList();

            if (jogosDoGenero.Count > 0)
            {
                generosDisponiveis.Add(
                    new GeneroVitrineResponseDto { Slug = meta.Slug, Nome = meta.Nome }
                );

                if (secoes.Count(s => s.Tipo == "JOGOS" && s.FiltroGenero is not null) < 4)
                {
                    jaExibidos.UnionWith(jogosDoGenero.Select(j => j.SteamAppId));
                    secoes.Add(
                        new SecaoVitrineResponseDto
                        {
                            Id = $"genero-{meta.Slug}",
                            Titulo = meta.TituloSecao,
                            Subtitulo = meta.SubtituloSecao,
                            Tipo = "JOGOS",
                            FiltroGenero = meta.Slug,
                            Jogos = jogosDoGenero,
                        }
                    );
                }
            }
        }

        return new VitrineHomeResponseDto
        {
            Destaques = destaques,
            GenerosDisponiveis = generosDisponiveis,
            Secoes = secoes,
        };
    }

    private async Task<CalorEngajamentoUtil.SinaisRecentes> CarregarSinaisRecentesAsync(
        CancellationToken cancellationToken
    )
    {
        if (recomendacaoRepository is null)
        {
            return new CalorEngajamentoUtil.SinaisRecentes();
        }

        try
        {
            return await CalorEngajamentoUtil.CarregarAsync(
                recomendacaoRepository,
                catalogoRepository,
                cacheService,
                cancellationToken
            );
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new CalorEngajamentoUtil.SinaisRecentes();
        }
    }

    private async Task<SecaoVitrineResponseDto?> MontarSecaoParaVoceAsync(
        int? idUsuarioAtual,
        CancellationToken cancellationToken
    )
    {
        if (idUsuarioAtual is null || recomendacaoService is null)
        {
            return null;
        }

        try
        {
            var recomendacoes = await recomendacaoService.ObterParaVoceAsync(
                idUsuarioAtual.Value,
                16,
                cancellationToken
            );
            if (recomendacoes.Itens.Count < MinimoJogosSecaoParaVoce)
            {
                return null;
            }

            return new SecaoVitrineResponseDto
            {
                Id = "para-voce",
                Titulo = "Para Você",
                Subtitulo =
                    recomendacoes.Origem == "conteudo"
                        ? "Escolhidos a partir dos gêneros que você mais curte"
                        : "Jogadores com gosto parecido com o seu curtiram estes",
                Tipo = "JOGOS",
                Jogos = recomendacoes.Itens,
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ValidationException)
        {
            return null;
        }
    }

    private SecaoVitrineResponseDto? MontarSecaoEmAlta(
        IReadOnlyList<JogoCatalogoRespostDto> jogosLocais,
        ContextoCuradoria contexto,
        IReadOnlyDictionary<int, Domain.Dtos.Loggers.Respost.JogoLoggerRespostDto> jogoLoggers
    )
    {
        var aquecidos = jogosLocais.Where(j => contexto.ObterCalorJogo(j.IdJogo) > 0).ToList();
        if (aquecidos.Count < MinimoJogosSecaoEmAlta)
        {
            return null;
        }

        var algoritmoTendencia = algoritmoCuradoriaFactory.Criar("tendencia");
        var itens = algoritmoTendencia
            .Ordenar(aquecidos.Select(j => (Jogo: j, Afinidade: 1.0)), contexto)
            .Take(10)
            .Select(r =>
            {
                jogoLoggers.TryGetValue(r.Jogo.IdJogo, out var logger);
                var total = logger is { TotalAvaliacoes: > 0 }
                    ? (int)logger.TotalAvaliacoes
                    : r.Jogo.TotalAvaliacoes;
                return CatalogoMapper.ToResumoResponse(
                    r.Jogo,
                    r.PontuacaoCuradoria,
                    r.MediaFogueiras,
                    r.Oferta,
                    total
                );
            })
            .ToList();

        return new SecaoVitrineResponseDto
        {
            Id = "em-alta-semana",
            Titulo = "Esquentando Esta Semana",
            Subtitulo = "Jogos com mais reviews, zeradas e curtidas nos últimos dias",
            Tipo = "JOGOS",
            Jogos = itens,
        };
    }

    /// <summary>
    /// Feed "Na Fogueira Agora": parte das reviews mais recentes e, para quem está logado, reordena por
    /// recência (meia-vida de 48h) × afinidade social (quem você segue e quem tem gosto parecido) × curtidas.
    /// </summary>
    private async Task<
        IReadOnlyList<Application.Dtos.Posts.Responses.PostResponseDto>
    > ObterFeedReviewsAsync(int? idUsuarioAtual, CancellationToken cancellationToken)
    {
        if (idUsuarioAtual is null || recomendacaoRepository is null)
        {
            return (
                await postRepository.ListarRecentesAsync(
                    QuantidadeReviewsFeed,
                    idUsuarioAtual,
                    cancellationToken
                )
            )
                .Select(PostMapper.ToPostResponse)
                .ToList();
        }

        var candidatos = await postRepository.ListarRecentesAsync(
            CandidatosReviewsFeed,
            idUsuarioAtual,
            cancellationToken
        );
        if (candidatos.Count == 0)
        {
            return [];
        }

        HashSet<int> seguindo;
        IReadOnlyDictionary<int, int> compatibilidade;

        try
        {
            seguindo = (
                await recomendacaoRepository.ListarIdsSeguindoAsync(
                    idUsuarioAtual.Value,
                    cancellationToken
                )
            ).ToHashSet();
            compatibilidade = recomendacaoService is null
                ? new Dictionary<int, int>()
                : await recomendacaoService.ObterMapaCompatibilidadeAsync(
                    idUsuarioAtual.Value,
                    candidatos.Select(c => c.IdUsuario),
                    cancellationToken
                );
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            seguindo = [];
            compatibilidade = new Dictionary<int, int>();
        }

        var agora = DateTime.UtcNow;

        return candidatos
            .Select(post =>
            {
                var recencia = PontuacaoEngajamentoRegra.FatorDecaimento(
                    post.DataCriacao,
                    agora,
                    MeiaVidaFeedHoras / 24.0
                );
                var afinidadeSocial =
                    1.0
                    + (seguindo.Contains(post.IdUsuario) ? 1.5 : 0.0)
                    + (compatibilidade.GetValueOrDefault(post.IdUsuario) / 100.0 * 1.2)
                    + (PontuacaoEngajamentoRegra.Saturar(post.QuantidadeCurtidas) * 0.25);
                return (Post: post, Pontuacao: recencia * afinidadeSocial);
            })
            .OrderByDescending(x => x.Pontuacao)
            .ThenByDescending(x => x.Post.DataCriacao)
            .Take(QuantidadeReviewsFeed)
            .Select(x => PostMapper.ToPostResponse(x.Post))
            .ToList();
    }
}
