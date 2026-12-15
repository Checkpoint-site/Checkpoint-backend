using Domain.Dtos.Catalogo.Limpeza;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class LimpezaCatalogoRepository(ApplicationDbContext context) : ILimpezaCatalogoRepository
{
    public async Task<IReadOnlyList<JogoVerificacaoLimpezaDto>> ListarLoteAsync(
        int aPartirDeIdJogo,
        int tamanhoLote,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Jogos.AsNoTracking()
            .Where(j => j.IdJogo > aPartirDeIdJogo)
            .OrderBy(j => j.IdJogo)
            .Take(Math.Clamp(tamanhoLote, 1, 500))
            .Select(j => new JogoVerificacaoLimpezaDto
            {
                IdJogo = j.IdJogo,
                SteamAppId = j.SteamAppId,
                Nome = j.Nome,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<JogoVerificacaoLimpezaDto?> ObterPorSteamAppIdAsync(
        int steamAppId,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Jogos.AsNoTracking()
            .Where(j => j.SteamAppId == steamAppId)
            .Select(j => new JogoVerificacaoLimpezaDto
            {
                IdJogo = j.IdJogo,
                SteamAppId = j.SteamAppId,
                Nome = j.Nome,
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> PossuiVinculosAsync(
        int idJogo,
        CancellationToken cancellationToken = default
    )
    {
        if (
            await context.Posts.AnyAsync(p => p.IdJogo == idJogo, cancellationToken)
            || await context.RegistrosDiario.AnyAsync(r => r.IdJogo == idJogo, cancellationToken)
            || await context.Favoritos.AnyAsync(
                f => f.JogoDestaquePerfilId == idJogo,
                cancellationToken
            )
        )
        {
            return true;
        }

        // As estantes guardam os IdJogo numa coluna JSON: a verificação é feita em memória.
        var listasEstantes = await context
            .Catalogos.AsNoTracking()
            .Select(c => c.Jogos)
            .ToListAsync(cancellationToken);

        return listasEstantes.Any(jogos => jogos.Contains(idJogo));
    }

    public async Task<ResultadoRemocaoJogo> RemoverSeSemVinculosAsync(
        int idJogo,
        CancellationToken cancellationToken = default
    )
    {
        var jogo = await context.Jogos.FirstOrDefaultAsync(
            j => j.IdJogo == idJogo,
            cancellationToken
        );
        if (jogo is null)
        {
            return ResultadoRemocaoJogo.NaoEncontrado;
        }

        if (await PossuiVinculosAsync(idJogo, cancellationToken))
        {
            return ResultadoRemocaoJogo.PossuiVinculos;
        }

        // O JogoLogger (métricas derivadas) é removido em cascata pelo banco.
        context.Jogos.Remove(jogo);
        await context.SaveChangesAsync(cancellationToken);
        return ResultadoRemocaoJogo.Removido;
    }
}
