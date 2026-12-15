using Domain.Dtos.Pesquisa.Commands;
using Domain.Dtos.Pesquisa.Respost;

namespace Domain.Interfaces.Repository;

public interface IPesquisaRepository
{
    Task<IReadOnlyList<JogoPesquisaRespostDto>> PesquisarJogosPorNomeAsync(
        PesquisarPorNomeCommandDto command,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<UsuarioPesquisaRespostDto>> PesquisarUsuariosPorNomeAsync(
        PesquisarPorNomeCommandDto command,
        CancellationToken cancellationToken = default
    );
}
