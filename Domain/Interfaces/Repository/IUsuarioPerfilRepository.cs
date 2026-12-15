using Domain.Dtos.Usuarios.Commands;
using Domain.Dtos.Usuarios.Respost;

namespace Domain.Interfaces.Repository;

public interface IUsuarioPerfilRepository
{
    Task<PerfilProprioRespostDto?> ObterMeuPerfilAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<PerfilProprioRespostDto> AtualizarMeuPerfilAsync(
        AtualizarPerfilUsuarioCommandDto command,
        CancellationToken cancellationToken = default
    );

    Task<string> SalvarFotoPerfilAsync(
        SalvarFotoPerfilCommandDto command,
        CancellationToken cancellationToken = default
    );

    Task RemoverFotoPerfilAsync(int idUsuario, CancellationToken cancellationToken = default);

    Task<FotoBinariaUsuarioRespostDto?> ObterFotoPerfilBinariaAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<UsuarioConexaoRespostDto>> ListarSeguidoresAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<UsuarioConexaoRespostDto>> ListarSeguindoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<ResultadoSeguirUsuarioRespostDto> SeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default
    );

    Task<ResultadoSeguirUsuarioRespostDto> DeixarDeSeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default
    );

    Task<PerfilPublicoBaseRespostDto?> ObterPerfilPublicoBaseAsync(
        string identificador,
        int? idUsuarioVisitante = null,
        CancellationToken cancellationToken = default
    );
}
