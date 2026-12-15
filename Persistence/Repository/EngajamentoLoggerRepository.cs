using Domain.Dtos.Catalogo;
using Domain.Dtos.Loggers.Commands;
using Domain.Dtos.Loggers.Respost;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Domain.Model;
using Domain.Regras;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class EngajamentoLoggerRepository(ApplicationDbContext context)
    : IEngajamentoLoggerRepository
{
    public async Task<IReadOnlyList<GeneroLoggerRespostDto>> ObterGeneroLoggersAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .GeneroLoggers.AsNoTracking()
            .Select(g => new GeneroLoggerRespostDto
            {
                IdLogger = g.IdLogger,
                Genero = g.Genero,
                QuantidadeCurtida = g.QuantidadeCurtida,
                PresencaPost = g.PresencaPost,
                PresencaComentario = g.PresencaComentario,
                PresencaFavoritos = g.PresencaFavoritos,
                PresencaPretendeJogar = g.PresencaPretendeJogar,
                UltimaAtualizacao = g.UltimaAtualizacao,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<JogoLoggerRespostDto?> ObterJogoLoggerAsync(
        int idJogo,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .JogoLoggers.AsNoTracking()
            .Where(j => j.IdJogo == idJogo)
            .Select(j => new JogoLoggerRespostDto
            {
                IdLogger = j.IdLogger,
                IdJogo = j.IdJogo,
                QuantidadeCurtida = j.QuantidadeCurtida,
                PresencaPost = j.PresencaPost,
                PresencaComentario = j.PresencaComentario,
                PresencaFavoritos = j.PresencaFavoritos,
                PresencaPretendeJogar = j.PresencaPretendeJogar,
                SomaFogueiras = j.SomaFogueiras,
                TotalAvaliacoes = j.TotalAvaliacoes,
                MediaFogueiras = j.MediaFogueiras,
                UltimaAtualizacao = j.UltimaAtualizacao,
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, JogoLoggerRespostDto>> ObterJogoLoggersPorJogosAsync(
        IEnumerable<int> idsJogos,
        CancellationToken cancellationToken = default
    )
    {
        var listaIds = idsJogos.Distinct().ToList();
        if (listaIds.Count == 0)
        {
            return new Dictionary<int, JogoLoggerRespostDto>();
        }

        return await context
            .JogoLoggers.AsNoTracking()
            .Where(j => listaIds.Contains(j.IdJogo))
            .Select(j => new JogoLoggerRespostDto
            {
                IdLogger = j.IdLogger,
                IdJogo = j.IdJogo,
                QuantidadeCurtida = j.QuantidadeCurtida,
                PresencaPost = j.PresencaPost,
                PresencaComentario = j.PresencaComentario,
                PresencaFavoritos = j.PresencaFavoritos,
                PresencaPretendeJogar = j.PresencaPretendeJogar,
                SomaFogueiras = j.SomaFogueiras,
                TotalAvaliacoes = j.TotalAvaliacoes,
                MediaFogueiras = j.MediaFogueiras,
                UltimaAtualizacao = j.UltimaAtualizacao,
            })
            .ToDictionaryAsync(j => j.IdJogo, cancellationToken);
    }

    public async Task AplicarImpactoEstanteAsync(
        ImpactoEngajamentoEstanteCommandDto command,
        CancellationToken cancellationToken = default
    )
    {
        var agora = DateTime.UtcNow;

        var jogoLogger = await ObterOuCriarJogoLoggerInternoAsync(
            command.IdJogo,
            cancellationToken
        );
        jogoLogger.PresencaFavoritos = AplicarDelta(
            jogoLogger.PresencaFavoritos,
            command.DeltaFavoritosJogo
        );
        jogoLogger.PresencaPretendeJogar = AplicarDelta(
            jogoLogger.PresencaPretendeJogar,
            command.DeltaPretendeJogarJogo
        );
        jogoLogger.UltimaAtualizacao = agora;

        var usuarioLogger = await ObterOuCriarUsuarioLoggerInternoAsync(
            command.IdUsuario,
            cancellationToken
        );
        usuarioLogger.PresencaFavoritos = AplicarDelta(
            usuarioLogger.PresencaFavoritos,
            command.DeltaFavoritosUsuario
        );
        usuarioLogger.UltimaAtualizacao = agora;

        foreach (var genero in command.Generos.Distinct())
        {
            var generoLogger = await ObterOuCriarGeneroLoggerInternoAsync(
                genero,
                cancellationToken
            );
            generoLogger.PresencaFavoritos = AplicarDelta(
                generoLogger.PresencaFavoritos,
                command.DeltaFavoritosGenero
            );
            generoLogger.PresencaPretendeJogar = AplicarDelta(
                generoLogger.PresencaPretendeJogar,
                command.DeltaPretendeJogarGenero
            );
            generoLogger.UltimaAtualizacao = agora;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task SincronizarAvaliacoesJogoEUsuarioAsync(
        int idJogo,
        int idUsuario,
        IReadOnlyList<Generos> generosJogo,
        int deltaPostsGenero = 0,
        CancellationToken cancellationToken = default
    )
    {
        var agora = DateTime.UtcNow;

        var notasDiarioJogo = await context
            .RegistrosDiario.AsNoTracking()
            .Where(r => r.IdJogo == idJogo && r.NotaFogueiras != null)
            .Select(r => new { r.IdUsuario, Nota = r.NotaFogueiras!.Value })
            .ToListAsync(cancellationToken);

        var postsAtivosJogo = await context
            .Posts.AsNoTracking()
            .Where(p => p.IdJogo == idJogo && !p.PostDeletado)
            .OrderByDescending(p => p.DataCriacao)
            .Select(p => new { p.IdUsuario, p.Fogueiras })
            .ToListAsync(cancellationToken);

        var mapaNotasJogo = new Dictionary<int, double>();
        foreach (var item in notasDiarioJogo)
        {
            mapaNotasJogo[item.IdUsuario] = item.Nota;
        }

        foreach (var post in postsAtivosJogo)
        {
            if (!mapaNotasJogo.ContainsKey(post.IdUsuario))
            {
                mapaNotasJogo[post.IdUsuario] = post.Fogueiras;
            }
        }

        var somaFogueirasJogo = Math.Round(mapaNotasJogo.Values.Sum(), 2);
        var totalAvaliacoesJogo = mapaNotasJogo.Count;

        var jogo = await context.Jogos.FirstOrDefaultAsync(
            j => j.IdJogo == idJogo,
            cancellationToken
        );
        if (jogo is not null)
        {
            jogo.TotalAvaliacoes = Math.Max(0, totalAvaliacoesJogo);
            jogo.MediaFogueiras = CalcularMediaFogueiras(
                somaFogueirasJogo,
                (ulong)jogo.TotalAvaliacoes
            );
        }

        var jogoLogger = await ObterOuCriarJogoLoggerInternoAsync(idJogo, cancellationToken);
        jogoLogger.PresencaPost = (ulong)postsAtivosJogo.Count;
        jogoLogger.SomaFogueiras = somaFogueirasJogo;
        jogoLogger.TotalAvaliacoes = (ulong)totalAvaliacoesJogo;
        var divisorJogo =
            jogoLogger.TotalAvaliacoes > 0 ? jogoLogger.TotalAvaliacoes : jogoLogger.PresencaPost;
        jogoLogger.MediaFogueiras = CalcularMediaFogueiras(jogoLogger.SomaFogueiras, divisorJogo);
        jogoLogger.UltimaAtualizacao = agora;

        var notasDiarioUsuario = await context
            .RegistrosDiario.AsNoTracking()
            .Where(r => r.IdUsuario == idUsuario && r.NotaFogueiras != null)
            .Select(r => new { r.IdJogo, Nota = r.NotaFogueiras!.Value })
            .ToListAsync(cancellationToken);

        var postsAtivosUsuario = await context
            .Posts.AsNoTracking()
            .Where(p => p.IdUsuario == idUsuario && !p.PostDeletado)
            .OrderByDescending(p => p.DataCriacao)
            .Select(p => new { p.IdJogo, p.Fogueiras })
            .ToListAsync(cancellationToken);

        var mapaNotasUsuario = new Dictionary<int, double>();
        foreach (var item in notasDiarioUsuario)
        {
            mapaNotasUsuario[item.IdJogo] = item.Nota;
        }

        foreach (var post in postsAtivosUsuario)
        {
            if (!mapaNotasUsuario.ContainsKey(post.IdJogo))
            {
                mapaNotasUsuario[post.IdJogo] = post.Fogueiras;
            }
        }

        var usuarioLogger = await ObterOuCriarUsuarioLoggerInternoAsync(
            idUsuario,
            cancellationToken
        );
        usuarioLogger.PresencaPost = (ulong)postsAtivosUsuario.Count;
        usuarioLogger.SomaFogueirasDadas = Math.Round(mapaNotasUsuario.Values.Sum(), 2);
        usuarioLogger.TotalAvaliacoes = (ulong)mapaNotasUsuario.Count;
        var divisorUsuario =
            usuarioLogger.TotalAvaliacoes > 0
                ? usuarioLogger.TotalAvaliacoes
                : usuarioLogger.PresencaPost;
        usuarioLogger.MediaFogueiras = CalcularMediaFogueiras(
            usuarioLogger.SomaFogueirasDadas,
            divisorUsuario
        );
        usuarioLogger.UltimaAtualizacao = agora;

        if (deltaPostsGenero != 0)
        {
            foreach (var genero in generosJogo.Distinct())
            {
                var generoLogger = await ObterOuCriarGeneroLoggerInternoAsync(
                    genero,
                    cancellationToken
                );
                generoLogger.PresencaPost = AplicarDelta(
                    generoLogger.PresencaPost,
                    deltaPostsGenero
                );
                generoLogger.UltimaAtualizacao = agora;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UsuarioPopularComunidadeDto>> ObterUsuariosPopularesAsync(
        int limite = 10,
        CancellationToken cancellationToken = default
    )
    {
        var quantidade = Math.Clamp(limite, 1, 50);

        var loggers = await (
            from logger in context.UsuarioLoggers.AsNoTracking()
            join usuario in context.Usuarios.AsNoTracking() on logger.IdUsuario equals usuario.Id
            where !usuario.ContaDeletada
            select new
            {
                Logger = logger,
                usuario.Nome,
                usuario.CodigoPublico,
                SeguidoresUsuario = usuario.QuantidadeSeguidores,
                PossuiFotoPerfil = usuario.FotoPerfil != null && usuario.FotoPerfil != string.Empty,
            }
        ).ToListAsync(cancellationToken);

        var agora = DateTime.UtcNow;
        var topUsuarios = loggers
            .Select(x =>
            {
                var seguidores = Math.Max(
                    x.Logger.QuantidadeSeguidores,
                    x.SeguidoresUsuario > 0 ? (ulong)x.SeguidoresUsuario : 0UL
                );

                var pontuacao = PontuacaoEngajamentoRegra.CalcularPontuacaoUsuario(
                    x.Logger.CurtidasRecebidas,
                    x.Logger.PresencaPost,
                    seguidores,
                    x.Logger.PresencaComentario,
                    x.Logger.PresencaFavoritos,
                    x.PossuiFotoPerfil,
                    x.Logger.UltimaAtualizacao,
                    agora
                );

                return new
                {
                    x.Logger,
                    x.Nome,
                    x.CodigoPublico,
                    QuantidadeSeguidores = seguidores,
                    x.PossuiFotoPerfil,
                    Pontuacao = pontuacao,
                };
            })
            .OrderByDescending(x => x.Pontuacao)
            .ThenBy(x => x.Nome)
            .Take(quantidade)
            .ToList();

        if (topUsuarios.Count == 0)
        {
            return [];
        }

        var idsUsuarios = topUsuarios.Select(u => u.Logger.IdUsuario).ToList();

        var relatos = await (
            from post in context.Posts.AsNoTracking()
            join jogo in context.Jogos.AsNoTracking() on post.IdJogo equals jogo.IdJogo
            where idsUsuarios.Contains(post.IdUsuario) && !post.PostDeletado
            orderby post.DataCriacao descending
            select new
            {
                post.IdUsuario,
                Relato = new RelatoResumoComunidadeDto
                {
                    IdPost = post.IdPost,
                    IdJogo = post.IdJogo,
                    SteamAppId = jogo.SteamAppId,
                    NomeJogo = jogo.Nome,
                    Titulo = post.Titulo,
                    Fogueiras = post.Fogueiras,
                    QuantidadeCurtidas = post.QuantidadeCurtidas,
                    TemSpoiler = post.TemSpoiler,
                    DataCriacao = post.DataCriacao,
                },
            }
        ).ToListAsync(cancellationToken);

        var relatosPorUsuario = relatos
            .GroupBy(r => r.IdUsuario)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<RelatoResumoComunidadeDto>)
                        g.Select(x => x.Relato).Take(3).ToList()
            );

        return topUsuarios
            .Select(u => new UsuarioPopularComunidadeDto
            {
                IdUsuario = u.Logger.IdUsuario,
                UltimaAtividade = u.Logger.UltimaAtualizacao,
                NomeUsuario = u.Nome,
                CodigoPublico = u.CodigoPublico,
                PresencaPost = u.Logger.PresencaPost,
                PresencaComentario = u.Logger.PresencaComentario,
                PresencaFavoritos = u.Logger.PresencaFavoritos,
                QuantidadeCurtida = u.Logger.QuantidadeCurtida,
                CurtidasRecebidas = u.Logger.CurtidasRecebidas,
                QuantidadeSeguidores = u.QuantidadeSeguidores,
                PossuiFotoPerfil = u.PossuiFotoPerfil,
                UltimosRelatos = relatosPorUsuario.TryGetValue(u.Logger.IdUsuario, out var ultimos)
                    ? ultimos
                    : [],
            })
            .ToList();
    }

    private async Task<GeneroLogger> ObterOuCriarGeneroLoggerInternoAsync(
        Generos genero,
        CancellationToken cancellationToken
    )
    {
        var local = context.GeneroLoggers.Local.FirstOrDefault(g => g.Genero == genero);
        if (local is not null)
        {
            return local;
        }

        var existente = await context.GeneroLoggers.FirstOrDefaultAsync(
            g => g.Genero == genero,
            cancellationToken
        );

        if (existente is not null)
        {
            return existente;
        }

        var novo = new GeneroLogger { Genero = genero, UltimaAtualizacao = DateTime.UtcNow };

        await context.GeneroLoggers.AddAsync(novo, cancellationToken);
        return novo;
    }

    private async Task<JogoLogger> ObterOuCriarJogoLoggerInternoAsync(
        int idJogo,
        CancellationToken cancellationToken
    )
    {
        var local = context.JogoLoggers.Local.FirstOrDefault(j => j.IdJogo == idJogo);
        if (local is not null)
        {
            return local;
        }

        var existente = await context.JogoLoggers.FirstOrDefaultAsync(
            j => j.IdJogo == idJogo,
            cancellationToken
        );

        if (existente is not null)
        {
            return existente;
        }

        var novo = new JogoLogger { IdJogo = idJogo, UltimaAtualizacao = DateTime.UtcNow };

        await context.JogoLoggers.AddAsync(novo, cancellationToken);
        return novo;
    }

    private async Task<UsuarioLogger> ObterOuCriarUsuarioLoggerInternoAsync(
        int idUsuario,
        CancellationToken cancellationToken
    )
    {
        var local = context.UsuarioLoggers.Local.FirstOrDefault(u => u.IdUsuario == idUsuario);
        if (local is not null)
        {
            return local;
        }

        var existente = await context.UsuarioLoggers.FirstOrDefaultAsync(
            u => u.IdUsuario == idUsuario,
            cancellationToken
        );

        if (existente is not null)
        {
            return existente;
        }

        var novo = new UsuarioLogger { IdUsuario = idUsuario, UltimaAtualizacao = DateTime.UtcNow };

        await context.UsuarioLoggers.AddAsync(novo, cancellationToken);
        return novo;
    }

    private static ulong AplicarDelta(ulong atual, int delta)
    {
        if (delta == 0)
        {
            return atual;
        }

        if (delta > 0)
        {
            return atual + (ulong)delta;
        }

        var decrescimo = (ulong)(-delta);
        return atual > decrescimo ? atual - decrescimo : 0UL;
    }

    private static double CalcularMediaFogueiras(double soma, ulong divisor) =>
        divisor > 0 ? Math.Round(Math.Clamp(soma / divisor, 0.0, 5.0), 2) : 0.0;
}
