using Application.Interfaces;
using Domain.Dtos.Diario.Respost;
using Domain.Interfaces.Repository;

namespace Application.Services;

/// <summary>
/// Manutenção: antes, apagar uma review mantinha a nota no diário. Agora a nota sai junto;
/// este serviço aplica a mesma regra às notas que já tinham ficado para trás.
/// </summary>
public class CorrecaoNotasService(
    IDiarioRepository diarioRepository,
    ICatalogoRepository catalogoRepository,
    IEngajamentoLoggerRepository loggerRepository
) : ICorrecaoNotasService
{
    public Task<IReadOnlyList<NotaOrfaRespostDto>> ListarNotasOrfasAsync(
        CancellationToken cancellationToken = default
    ) => diarioRepository.ListarNotasOrfasAsync(cancellationToken);

    public async Task<int> CorrigirAsync(CancellationToken cancellationToken = default)
    {
        var orfas = await diarioRepository.ListarNotasOrfasAsync(cancellationToken);

        foreach (var nota in orfas)
        {
            await diarioRepository.RemoverNotaAsync(nota.IdUsuario, nota.IdJogo, cancellationToken);

            var jogo = await catalogoRepository.ObterPorIdAsync(nota.IdJogo, cancellationToken);
            await loggerRepository.SincronizarAvaliacoesJogoEUsuarioAsync(
                nota.IdJogo,
                nota.IdUsuario,
                jogo?.Generos ?? [],
                deltaPostsGenero: 0,
                cancellationToken
            );
        }

        return orfas.Count;
    }
}
