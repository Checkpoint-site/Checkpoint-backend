using Domain.Dtos.Denuncias.Commands;
using Domain.Dtos.Denuncias.Respost;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class DenunciaRepository(ApplicationDbContext context) : IDenunciaRepository
{
    public async Task<DenunciaRespostDto> CriarAsync(
        CriarDenunciaCommandDto command,
        CancellationToken cancellationToken = default
    )
    {
        var entidade = new Denuncia
        {
            IdUsuarioDenunciante = command.IdUsuarioDenunciante,
            TipoAlvo = command.TipoAlvo,
            IdPost = command.IdPost,
            IdComentario = command.IdComentario,
            IdUsuarioAlvo = command.IdUsuarioAlvo,
            Categoria = command.Categoria,
            Descricao = command.Descricao.Trim(),
            Status = StatusDenuncia.Pendente,
            DataCriacao = DateTime.UtcNow,
        };

        await context.Denuncias.AddAsync(entidade, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return (await ObterDetalhePorIdAsync(entidade.IdDenuncia, cancellationToken))!;
    }

    public async Task<bool> ExisteDenunciaPendenteAsync(
        int idUsuarioDenunciante,
        TipoAlvoDenuncia tipoAlvo,
        int? idPost,
        int? idComentario,
        int? idUsuarioAlvo,
        CancellationToken cancellationToken = default
    )
    {
        var query = context
            .Denuncias.AsNoTracking()
            .Where(d =>
                d.IdUsuarioDenunciante == idUsuarioDenunciante
                && d.TipoAlvo == tipoAlvo
                && d.Status == StatusDenuncia.Pendente
            );

        query = tipoAlvo switch
        {
            TipoAlvoDenuncia.Post => query.Where(d => d.IdPost == idPost),
            TipoAlvoDenuncia.Comentario => query.Where(d => d.IdComentario == idComentario),
            TipoAlvoDenuncia.Usuario => query.Where(d => d.IdUsuarioAlvo == idUsuarioAlvo),
            _ => query,
        };

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<Denuncia?> ObterPorIdAsync(
        int idDenuncia,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Denuncias.Include(d => d.UsuarioDenunciante)
            .Include(d => d.UsuarioAlvo)
            .Include(d => d.Post)
            .Include(d => d.Comentario)
            .Include(d => d.Avaliador)
            .FirstOrDefaultAsync(d => d.IdDenuncia == idDenuncia, cancellationToken);
    }

    public async Task<DenunciaRespostDto?> ObterDetalhePorIdAsync(
        int idDenuncia,
        CancellationToken cancellationToken = default
    )
    {
        var denuncia = await context
            .Denuncias.AsNoTracking()
            .Include(d => d.UsuarioDenunciante)
            .Include(d => d.UsuarioAlvo)
            .Include(d => d.Post)
            .Include(d => d.Comentario)
            .Include(d => d.Avaliador)
            .FirstOrDefaultAsync(d => d.IdDenuncia == idDenuncia, cancellationToken);

        return denuncia is null ? null : Mapear(denuncia);
    }

    public async Task<IReadOnlyList<DenunciaRespostDto>> ListarAsync(
        StatusDenuncia? status = null,
        TipoAlvoDenuncia? tipoAlvo = null,
        int limite = 50,
        CancellationToken cancellationToken = default
    )
    {
        var query = context
            .Denuncias.AsNoTracking()
            .Include(d => d.UsuarioDenunciante)
            .Include(d => d.UsuarioAlvo)
            .Include(d => d.Post)
            .Include(d => d.Comentario)
            .Include(d => d.Avaliador)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        if (tipoAlvo.HasValue)
        {
            query = query.Where(d => d.TipoAlvo == tipoAlvo.Value);
        }

        var itens = await query
            .OrderByDescending(d => d.DataCriacao)
            .ThenByDescending(d => d.IdDenuncia)
            .Take(limite)
            .ToListAsync(cancellationToken);

        return itens.Select(Mapear).ToList();
    }

    public async Task<int> ContarPendentesAsync(CancellationToken cancellationToken = default)
    {
        return await context
            .Denuncias.AsNoTracking()
            .CountAsync(d => d.Status == StatusDenuncia.Pendente, cancellationToken);
    }

    public async Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
    }

    private static DenunciaRespostDto Mapear(Denuncia d)
    {
        string? previa = d.TipoAlvo switch
        {
            TipoAlvoDenuncia.Post => d.Post is not null
                ? Resumir(
                    !string.IsNullOrWhiteSpace(d.Post.Conteudo) ? d.Post.Conteudo : d.Post.Titulo,
                    160
                )
                : null,
            TipoAlvoDenuncia.Comentario => d.Comentario is not null
                ? Resumir(d.Comentario.Conteudo, 160)
                : null,
            TipoAlvoDenuncia.Usuario => d.UsuarioAlvo?.Nome,
            _ => null,
        };

        string? linkAlvo = d.TipoAlvo switch
        {
            TipoAlvoDenuncia.Post when d.IdPost.HasValue => $"/review/{d.IdPost.Value}",
            TipoAlvoDenuncia.Comentario when d.Comentario is not null =>
                $"/review/{d.Comentario.IdPost}",
            TipoAlvoDenuncia.Comentario when d.IdPost.HasValue => $"/review/{d.IdPost.Value}",
            TipoAlvoDenuncia.Usuario
                when !string.IsNullOrWhiteSpace(d.UsuarioAlvo?.CodigoPublico) =>
                $"/perfil/{d.UsuarioAlvo!.CodigoPublico}",
            _ => null,
        };

        return new DenunciaRespostDto
        {
            IdDenuncia = d.IdDenuncia,
            IdUsuarioDenunciante = d.IdUsuarioDenunciante,
            NomeDenunciante = d.UsuarioDenunciante?.Nome ?? "Jogador",
            CodigoPublicoDenunciante = d.UsuarioDenunciante?.CodigoPublico ?? string.Empty,
            TipoAlvo = d.TipoAlvo,
            IdPost = d.IdPost ?? d.Comentario?.IdPost,
            IdComentario = d.IdComentario,
            IdUsuarioAlvo = d.IdUsuarioAlvo,
            NomeUsuarioAlvo = d.UsuarioAlvo?.Nome,
            CodigoPublicoUsuarioAlvo = d.UsuarioAlvo?.CodigoPublico,
            PreviaConteudoAlvo = previa,
            LinkAlvo = linkAlvo,
            Categoria = d.Categoria,
            Descricao = d.Descricao,
            Status = d.Status,
            IdAvaliador = d.IdAvaliador,
            NomeAvaliador = d.Avaliador?.Nome,
            ObservacaoResolucao = d.ObservacaoResolucao,
            DataCriacao = d.DataCriacao,
            DataResolucao = d.DataResolucao,
        };
    }

    private static string Resumir(string? texto, int max)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;
        var limpo = texto.Trim();
        return limpo.Length <= max ? limpo : $"{limpo[..(max - 1)].TrimEnd()}…";
    }
}
