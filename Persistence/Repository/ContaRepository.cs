using Domain.Dtos.Conta.Respost;
using Domain.Interfaces.Repository;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class ContaRepository(ApplicationDbContext context) : IContaRepository
{
    // Domínio reservado (RFC 2606): nunca recebe e-mail e nunca colide com um cadastro real.
    private const string DominioEmailContaExcluida = "conta-excluida.invalid";

    public async Task<SituacaoContaRespostDto?> ObterSituacaoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Usuarios.AsNoTracking()
            .Where(u => u.Id == idUsuario && !u.ContaDeletada)
            .Select(u => new SituacaoContaRespostDto
            {
                TipoPerfil = u.TipoPerfil,
                SuspensoAte = u.SuspensoAte,
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CredenciaisContaRespostDto?> ObterCredenciaisAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Usuarios.AsNoTracking()
            .Where(u => u.Id == idUsuario && !u.ContaDeletada)
            .Select(u => new CredenciaisContaRespostDto
            {
                Id = u.Id,
                Nome = u.Nome,
                Email = u.Email,
                Senha = u.Senha,
                TipoPerfil = u.TipoPerfil,
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> EmailEmUsoAsync(
        string email,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Usuarios.AsNoTracking()
            .AnyAsync(u => u.Email == email, cancellationToken);
    }

    public async Task AtualizarSenhaAsync(
        int idUsuario,
        string senhaHash,
        CancellationToken cancellationToken = default
    )
    {
        await context
            .Usuarios.Where(u => u.Id == idUsuario && !u.ContaDeletada)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Senha, senhaHash), cancellationToken);
    }

    public async Task<bool> AtualizarEmailAsync(
        int idUsuario,
        string novoEmail,
        CancellationToken cancellationToken = default
    )
    {
        if (await EmailEmUsoAsync(novoEmail, cancellationToken))
        {
            return false;
        }

        try
        {
            var linhasAfetadas = await context
                .Usuarios.Where(u => u.Id == idUsuario && !u.ContaDeletada)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Email, novoEmail), cancellationToken);

            return linhasAfetadas > 0;
        }
        catch (DbUpdateException)
        {
            // Outro cadastro levou o e-mail entre a checagem e a gravação (índice único).
            if (await EmailEmUsoAsync(novoEmail, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public async Task MarcarContaDeletadaAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var usuario = await context.Usuarios.FirstOrDefaultAsync(
            u => u.Id == idUsuario && !u.ContaDeletada,
            cancellationToken
        );

        if (usuario is null)
        {
            return;
        }

        usuario.ContaDeletada = true;

        // O índice de e-mail é único: trocar o endereço por um marcador libera o e-mail
        // original para que a pessoa possa criar uma conta nova com ele.
        usuario.Email = $"{usuario.Id}.{Guid.NewGuid():N}@{DominioEmailContaExcluida}";

        usuario.FotoPerfil = null;
        usuario.BiografiaGamer = null;

        var foto = await context.FotosPerfilUsuarios.FirstOrDefaultAsync(
            f => f.IdUsuario == idUsuario,
            cancellationToken
        );

        if (foto is not null)
        {
            context.FotosPerfilUsuarios.Remove(foto);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
