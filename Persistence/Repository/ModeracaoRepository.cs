using Domain.Dtos.Moderacao.Respost;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class ModeracaoRepository(ApplicationDbContext context) : IModeracaoRepository
{
    public async Task<Usuario?> ObterUsuarioAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await context.Usuarios.FirstOrDefaultAsync(
            u => u.Id == idUsuario && !u.ContaDeletada,
            cancellationToken
        );
    }

    public async Task<Post?> ObterPostAsync(
        int idPost,
        CancellationToken cancellationToken = default
    )
    {
        return await context.Posts.FirstOrDefaultAsync(p => p.IdPost == idPost, cancellationToken);
    }

    public async Task<Comentario?> ObterComentarioAsync(
        int idComentario,
        CancellationToken cancellationToken = default
    )
    {
        return await context.Comentarios.FirstOrDefaultAsync(
            c => c.IdComentario == idComentario,
            cancellationToken
        );
    }

    public async Task<SolicitacaoModerador?> ObterUltimaSolicitacaoAprovadaAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .SolicitacoesModerador.Where(s =>
                s.IdUsuarioSolicitante == idUsuario
                && s.Status == StatusSolicitacaoModerador.Aprovada
            )
            .OrderByDescending(s => s.DataCriacao)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<int>> ListarIdsAdminsAtivosAsync(
        int? excluirUsuarioId = null,
        CancellationToken cancellationToken = default
    )
    {
        var agora = DateTime.UtcNow;
        return await context
            .Usuarios.AsNoTracking()
            .Where(u =>
                u.TipoPerfil == TipoPerfilUsuario.Admin
                && !u.ContaDeletada
                && (u.SuspensoAte == null || u.SuspensoAte <= agora)
                && (!excluirUsuarioId.HasValue || u.Id != excluirUsuarioId.Value)
            )
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task RegistrarAsync(
        AcaoModeracao acao,
        IReadOnlyList<CriarNotificacaoCommandDto> notificacoes,
        CancellationToken cancellationToken = default
    )
    {
        await context.AcoesModeracao.AddAsync(acao, cancellationToken);

        foreach (var comando in notificacoes)
        {
            await context.Notificacoes.AddAsync(
                new Notificacao
                {
                    IdUsuarioDestino = comando.IdUsuarioDestino,
                    IdUsuarioOrigem = comando.IdUsuarioOrigem,
                    Tipo = comando.Tipo,
                    Titulo = Limitar(comando.Titulo, 140),
                    Mensagem = Limitar(comando.Mensagem, 500),
                    LinkDestino = comando.LinkDestino,
                    IdReferencia = comando.IdReferencia,
                    DataCriacao = acao.DataCriacao,
                },
                cancellationToken
            );
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AcaoModeracaoRespostDto>> ListarHistoricoAsync(
        int limite,
        int? idUsuarioAlvo = null,
        CancellationToken cancellationToken = default
    )
    {
        var consulta = context.AcoesModeracao.AsNoTracking();
        if (idUsuarioAlvo.HasValue)
        {
            consulta = consulta.Where(a => a.IdUsuarioAlvo == idUsuarioAlvo.Value);
        }

        return await consulta
            .OrderByDescending(a => a.DataCriacao)
            .ThenByDescending(a => a.Id)
            .Take(limite)
            .Select(a => new AcaoModeracaoRespostDto
            {
                Id = a.Id,
                Tipo = a.Tipo,
                IdModerador = a.IdModerador,
                NomeModerador = a.Moderador!.Nome,
                PerfilModerador = a.Moderador!.TipoPerfil,
                IdUsuarioAlvo = a.IdUsuarioAlvo,
                NomeUsuarioAlvo = a.UsuarioAlvo != null ? a.UsuarioAlvo.Nome : null,
                CodigoUsuarioAlvo =
                    a.UsuarioAlvo != null && !a.UsuarioAlvo.ContaDeletada
                        ? a.UsuarioAlvo.CodigoPublico
                        : null,
                IdPost = a.IdPost,
                IdComentario = a.IdComentario,
                Motivo = a.Motivo,
                Descricao = a.Descricao,
                DataCriacao = a.DataCriacao,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ModeradorRespostDto>> ListarModeradoresAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Usuarios.AsNoTracking()
            .Where(u => u.TipoPerfil == TipoPerfilUsuario.Moderador && !u.ContaDeletada)
            .OrderBy(u => u.Nome)
            .Select(u => new ModeradorRespostDto
            {
                Id = u.Id,
                Nome = u.Nome,
                CodigoPublico = u.CodigoPublico,
                FotoPerfil = u.FotoPerfil,
                TotalAcoes = context.AcoesModeracao.Count(a => a.IdModerador == u.Id),
            })
            .ToListAsync(cancellationToken);
    }

    private static string Limitar(string texto, int maximo) =>
        texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";
}
