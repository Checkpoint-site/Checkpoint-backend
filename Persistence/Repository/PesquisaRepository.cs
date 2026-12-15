using Domain.Dtos.Pesquisa.Commands;
using Domain.Dtos.Pesquisa.Respost;
using Domain.Interfaces.Repository;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class PesquisaRepository(ApplicationDbContext context) : IPesquisaRepository
{
    public async Task<IReadOnlyList<JogoPesquisaRespostDto>> PesquisarJogosPorNomeAsync(
        PesquisarPorNomeCommandDto command,
        CancellationToken cancellationToken = default
    )
    {
        var termo = command.Termo.Trim();

        return await context
            .Jogos.AsNoTracking()
            .Where(j => j.Nome.Contains(termo))
            .OrderByDescending(j => j.Nome.StartsWith(termo))
            .ThenByDescending(j => j.TotalAvaliacoes)
            .ThenByDescending(j => j.TotalRecomendacoes)
            .ThenBy(j => j.Nome)
            .Take(command.Limite)
            .Select(j => new JogoPesquisaRespostDto
            {
                IdJogo = j.IdJogo,
                SteamAppId = j.SteamAppId,
                Nome = j.Nome,
                Imagem = j.Imagem,
                Desenvolvedora = j.Desenvolvedora,
                AnoLancamento = j.AnoLancamento,
                MediaFogueiras = j.MediaFogueiras,
                TotalAvaliacoes = j.TotalAvaliacoes,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UsuarioPesquisaRespostDto>> PesquisarUsuariosPorNomeAsync(
        PesquisarPorNomeCommandDto command,
        CancellationToken cancellationToken = default
    )
    {
        var termo = command.Termo.Trim();

        return await context
            .Usuarios.AsNoTracking()
            .Where(u => !u.ContaDeletada && u.Nome.Contains(termo))
            .OrderByDescending(u => u.Nome.StartsWith(termo))
            .ThenByDescending(u => u.QuantidadeSeguidores)
            .ThenBy(u => u.Nome)
            .Take(command.Limite)
            .Select(u => new UsuarioPesquisaRespostDto
            {
                IdUsuario = u.Id,
                CodigoPublico = u.CodigoPublico,
                Nome = u.Nome,
                FotoPerfil = u.FotoPerfil,
                BiografiaGamer = u.BiografiaGamer,
                QuantidadeSeguidores = u.QuantidadeSeguidores,
            })
            .ToListAsync(cancellationToken);
    }
}
