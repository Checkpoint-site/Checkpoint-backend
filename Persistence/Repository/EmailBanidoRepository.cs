using Domain.Interfaces.Repository;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class EmailBanidoRepository(ApplicationDbContext context) : IEmailBanidoRepository
{
    public static string Normalizar(string email) => email.Trim().ToLowerInvariant();

    public async Task<bool> EstaBanidoAsync(
        string email,
        CancellationToken cancellationToken = default
    )
    {
        var normalizado = Normalizar(email);
        return await context
            .EmailsBanidos.AsNoTracking()
            .AnyAsync(e => e.Email == normalizado, cancellationToken);
    }

    public async Task BanirAsync(
        string email,
        int? idUsuarioBanido,
        int idAdmin,
        string motivo,
        CancellationToken cancellationToken = default
    )
    {
        var normalizado = Normalizar(email);
        if (await EstaBanidoAsync(normalizado, cancellationToken))
        {
            return;
        }

        await context.EmailsBanidos.AddAsync(
            new EmailBanido
            {
                Email = normalizado,
                IdUsuarioBanido = idUsuarioBanido,
                IdAdmin = idAdmin,
                Motivo = motivo,
                DataCriacao = DateTime.UtcNow,
            },
            cancellationToken
        );

        await context.SaveChangesAsync(cancellationToken);
    }
}
