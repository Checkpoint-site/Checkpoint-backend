using Domain.Dtos.Recomendacao.Respost;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class RecomendacaoRepository(ApplicationDbContext context) : IRecomendacaoRepository
{
    public async Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ListarInteracoesAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await ListarInteracoesInternoAsync(idUsuario: null, cancellationToken);
    }

    public async Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ListarInteracoesUsuarioAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await ListarInteracoesInternoAsync(idUsuario, cancellationToken);
    }

    public async Task<IReadOnlyList<EventoEngajamentoJogoRespostDto>> ListarEventosRecentesAsync(
        DateTime desdeUtc,
        CancellationToken cancellationToken = default
    )
    {
        var reviews = await (
            from post in context.Posts.AsNoTracking()
            join usuario in context.Usuarios.AsNoTracking() on post.IdUsuario equals usuario.Id
            where !post.PostDeletado && !usuario.ContaDeletada && post.DataCriacao >= desdeUtc
            select new EventoEngajamentoJogoRespostDto
            {
                IdJogo = post.IdJogo,
                Tipo = TipoEventoEngajamento.Review,
                DataEvento = post.DataCriacao,
                Nota = post.Fogueiras,
            }
        ).ToListAsync(cancellationToken);

        var registros = await context
            .RegistrosDiario.AsNoTracking()
            .Where(r => r.DataAtualizacao >= desdeUtc)
            .Select(r => new
            {
                r.IdJogo,
                r.Status,
                r.DataAtualizacao,
            })
            .ToListAsync(cancellationToken);

        var curtidas = await (
            from curtida in context.CurtidasPosts.AsNoTracking()
            join post in context.Posts.AsNoTracking() on curtida.IdPost equals post.IdPost
            where !post.PostDeletado && curtida.DataCriacao >= desdeUtc
            select new EventoEngajamentoJogoRespostDto
            {
                IdJogo = post.IdJogo,
                Tipo = TipoEventoEngajamento.CurtidaReview,
                DataEvento = curtida.DataCriacao,
            }
        ).ToListAsync(cancellationToken);

        var eventosRegistro = registros.Select(r => new EventoEngajamentoJogoRespostDto
        {
            IdJogo = r.IdJogo,
            Tipo = r.Status switch
            {
                StatusJornada.Zerado => TipoEventoEngajamento.Zerado,
                StatusJornada.Abandonado => TipoEventoEngajamento.Abandonado,
                _ => TipoEventoEngajamento.RegistroDiario,
            },
            DataEvento = r.DataAtualizacao,
        });

        return [.. reviews, .. eventosRegistro, .. curtidas];
    }

    public async Task<IReadOnlyList<int>> ListarIdsSeguindoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .UsuariosSeguidores.AsNoTracking()
            .Where(r => r.IdSeguidor == idUsuario)
            .Select(r => r.IdSeguido)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UsuarioResumoRecomendacaoRespostDto>> ObterUsuariosPorIdsAsync(
        IEnumerable<int> idsUsuarios,
        CancellationToken cancellationToken = default
    )
    {
        var ids = idsUsuarios.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        return await context
            .Usuarios.AsNoTracking()
            .Where(u => ids.Contains(u.Id) && !u.ContaDeletada)
            .Select(u => new UsuarioResumoRecomendacaoRespostDto
            {
                IdUsuario = u.Id,
                CodigoPublico = u.CodigoPublico,
                Nome = u.Nome,
                FotoPerfil = u.FotoPerfil,
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<InteracaoUsuarioJogoRespostDto>> ListarInteracoesInternoAsync(
        int? idUsuario,
        CancellationToken cancellationToken
    )
    {
        var idsUsuariosAtivos = context
            .Usuarios.AsNoTracking()
            .Where(u => !u.ContaDeletada)
            .Select(u => u.Id);

        var registrosQuery = context
            .RegistrosDiario.AsNoTracking()
            .Where(r => idsUsuariosAtivos.Contains(r.IdUsuario));

        var favoritosQuery = context
            .Favoritos.AsNoTracking()
            .Where(f => idsUsuariosAtivos.Contains(f.IdUsuario));

        var pretendeJogarQuery = context
            .PretendeJogar.AsNoTracking()
            .Where(p => idsUsuariosAtivos.Contains(p.IdUsuario));

        if (idUsuario.HasValue)
        {
            registrosQuery = registrosQuery.Where(r => r.IdUsuario == idUsuario.Value);
            favoritosQuery = favoritosQuery.Where(f => f.IdUsuario == idUsuario.Value);
            pretendeJogarQuery = pretendeJogarQuery.Where(p => p.IdUsuario == idUsuario.Value);
        }

        var registros = await registrosQuery
            .Select(r => new
            {
                r.IdUsuario,
                r.IdJogo,
                r.Jogado,
                r.Status,
                r.NotaFogueiras,
                r.DataAtualizacao,
            })
            .ToListAsync(cancellationToken);

        var favoritos = await favoritosQuery
            .Select(f => new
            {
                f.IdUsuario,
                f.Jogos,
                f.DataAtualizacao,
            })
            .ToListAsync(cancellationToken);

        var pretendeJogar = await pretendeJogarQuery
            .Select(p => new
            {
                p.IdUsuario,
                p.Jogos,
                p.DataAtualizacao,
            })
            .ToListAsync(cancellationToken);

        var mapa = new Dictionary<(int IdUsuario, int IdJogo), InteracaoUsuarioJogoRespostDto>();

        foreach (var r in registros)
        {
            mapa[(r.IdUsuario, r.IdJogo)] = new InteracaoUsuarioJogoRespostDto
            {
                IdUsuario = r.IdUsuario,
                IdJogo = r.IdJogo,
                Jogado = r.Jogado,
                Status = r.Status,
                Nota = r.NotaFogueiras,
                PretendeJogar = r.Status == StatusJornada.QueroJogar,
                DataAtualizacao = r.DataAtualizacao,
            };
        }

        void Mesclar(int idUsuarioEstante, IEnumerable<int> jogos, DateTime data, bool favorito)
        {
            foreach (var idJogo in jogos.Distinct())
            {
                var chave = (idUsuarioEstante, idJogo);
                var existente = mapa.TryGetValue(chave, out var atual)
                    ? atual
                    : new InteracaoUsuarioJogoRespostDto
                    {
                        IdUsuario = idUsuarioEstante,
                        IdJogo = idJogo,
                        DataAtualizacao = data,
                    };

                mapa[chave] = favorito
                    ? existente with
                    {
                        Favorito = true,
                    }
                    : existente with
                    {
                        PretendeJogar = true,
                    };
            }
        }

        foreach (var f in favoritos)
        {
            Mesclar(f.IdUsuario, f.Jogos, f.DataAtualizacao, favorito: true);
        }

        foreach (var p in pretendeJogar)
        {
            Mesclar(p.IdUsuario, p.Jogos, p.DataAtualizacao, favorito: false);
        }

        return mapa.Values.ToList();
    }
}
