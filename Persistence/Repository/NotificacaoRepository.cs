using Domain.Dtos.Notificacoes.Commands;
using Domain.Dtos.Notificacoes.Respost;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class NotificacaoRepository(ApplicationDbContext context) : INotificacaoRepository
{
    public async Task<NotificacaoRespostDto> CriarAsync(
        CriarNotificacaoCommandDto command,
        CancellationToken cancellationToken = default
    )
    {
        var entidade = new Notificacao
        {
            IdUsuarioDestino = command.IdUsuarioDestino,
            IdUsuarioOrigem = command.IdUsuarioOrigem,
            Tipo = command.Tipo,
            Titulo = command.Titulo.Trim(),
            Mensagem = command.Mensagem.Trim(),
            LinkDestino = string.IsNullOrWhiteSpace(command.LinkDestino)
                ? null
                : command.LinkDestino.Trim(),
            IdReferencia = command.IdReferencia,
            Lida = false,
            DataCriacao = DateTime.UtcNow,
        };

        await context.Notificacoes.AddAsync(entidade, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        Usuario? origem = null;
        if (entidade.IdUsuarioOrigem.HasValue)
        {
            origem = await context
                .Usuarios.AsNoTracking()
                .FirstOrDefaultAsync(
                    u => u.Id == entidade.IdUsuarioOrigem.Value,
                    cancellationToken
                );
        }

        return Mapear(entidade, origem);
    }

    public async Task CriarEmLoteAsync(
        IEnumerable<CriarNotificacaoCommandDto> commands,
        CancellationToken cancellationToken = default
    )
    {
        var agora = DateTime.UtcNow;
        var entidades = commands
            .Select(command => new Notificacao
            {
                IdUsuarioDestino = command.IdUsuarioDestino,
                IdUsuarioOrigem = command.IdUsuarioOrigem,
                Tipo = command.Tipo,
                Titulo = command.Titulo.Trim(),
                Mensagem = command.Mensagem.Trim(),
                LinkDestino = string.IsNullOrWhiteSpace(command.LinkDestino)
                    ? null
                    : command.LinkDestino.Trim(),
                IdReferencia = command.IdReferencia,
                Lida = false,
                DataCriacao = agora,
            })
            .ToList();

        if (entidades.Count == 0)
        {
            return;
        }

        await context.Notificacoes.AddRangeAsync(entidades, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificacaoRespostDto>> ListarPorUsuarioAsync(
        int idUsuario,
        bool apenasNaoLidas = false,
        int limite = 30,
        CancellationToken cancellationToken = default
    )
    {
        var query = context
            .Notificacoes.AsNoTracking()
            .Include(n => n.UsuarioOrigem)
            .Where(n => n.IdUsuarioDestino == idUsuario);

        if (apenasNaoLidas)
        {
            query = query.Where(n => !n.Lida);
        }

        var itens = await query
            .OrderByDescending(n => n.DataCriacao)
            .ThenByDescending(n => n.IdNotificacao)
            .Take(limite)
            .ToListAsync(cancellationToken);

        return itens.Select(n => Mapear(n, n.UsuarioOrigem)).ToList();
    }

    public async Task<int> ContarNaoLidasAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Notificacoes.AsNoTracking()
            .CountAsync(n => n.IdUsuarioDestino == idUsuario && !n.Lida, cancellationToken);
    }

    public async Task<NotificacaoRespostDto?> MarcarComoLidaAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var notificacao = await context
            .Notificacoes.Include(n => n.UsuarioOrigem)
            .FirstOrDefaultAsync(
                n => n.IdNotificacao == idNotificacao && n.IdUsuarioDestino == idUsuario,
                cancellationToken
            );

        if (notificacao is null)
        {
            return null;
        }

        if (!notificacao.Lida)
        {
            notificacao.Lida = true;
            notificacao.DataLeitura = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
        }

        return Mapear(notificacao, notificacao.UsuarioOrigem);
    }

    public async Task<int> MarcarTodasComoLidasAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var naoLidas = await context
            .Notificacoes.Where(n => n.IdUsuarioDestino == idUsuario && !n.Lida)
            .ToListAsync(cancellationToken);

        if (naoLidas.Count == 0)
        {
            return 0;
        }

        var agora = DateTime.UtcNow;
        foreach (var item in naoLidas)
        {
            item.Lida = true;
            item.DataLeitura = agora;
        }

        await context.SaveChangesAsync(cancellationToken);
        return naoLidas.Count;
    }

    public async Task<bool> ExcluirAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var notificacao = await context.Notificacoes.FirstOrDefaultAsync(
            n => n.IdNotificacao == idNotificacao && n.IdUsuarioDestino == idUsuario,
            cancellationToken
        );

        if (notificacao is null)
        {
            return false;
        }

        context.Notificacoes.Remove(notificacao);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<int>> ListarIdsModeradoresEAdminsAtivosAsync(
        int? excluirUsuarioId = null,
        CancellationToken cancellationToken = default
    )
    {
        var agora = DateTime.UtcNow;

        return await context
            .Usuarios.AsNoTracking()
            .Where(u =>
                !u.ContaDeletada
                && (u.SuspensoAte == null || u.SuspensoAte <= agora)
                && (
                    u.TipoPerfil == TipoPerfilUsuario.Moderador
                    || u.TipoPerfil == TipoPerfilUsuario.Admin
                )
                && (!excluirUsuarioId.HasValue || u.Id != excluirUsuarioId.Value)
            )
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<string?> ObterNomeUsuarioAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Usuarios.AsNoTracking()
            .Where(u => u.Id == idUsuario)
            .Select(u => u.Nome)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static NotificacaoRespostDto Mapear(Notificacao entidade, Usuario? origem) =>
        new()
        {
            IdNotificacao = entidade.IdNotificacao,
            IdUsuarioDestino = entidade.IdUsuarioDestino,
            IdUsuarioOrigem = entidade.IdUsuarioOrigem,
            NomeUsuarioOrigem = origem?.Nome,
            FotoPerfilUsuarioOrigem = origem?.FotoPerfil,
            Tipo = entidade.Tipo,
            Titulo = entidade.Titulo,
            Mensagem = entidade.Mensagem,
            LinkDestino = entidade.LinkDestino,
            IdReferencia = entidade.IdReferencia,
            Lida = entidade.Lida,
            DataCriacao = entidade.DataCriacao,
            DataLeitura = entidade.DataLeitura,
        };
}
