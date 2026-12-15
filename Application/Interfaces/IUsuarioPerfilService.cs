using Application.Dtos.Usuarios.Requests;
using Application.Dtos.Usuarios.Responses;
using Domain.Dtos.Usuarios.Respost;

namespace Application.Interfaces;

public interface IUsuarioPerfilService
{
    Task<MeuPerfilResponseDto> ObterMeuPerfilAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<MeuPerfilResponseDto> AtualizarMeuPerfilAsync(
        int idUsuario,
        AtualizarMeuPerfilRequestDto request,
        CancellationToken cancellationToken = default
    );

    Task<AtualizarFotoPerfilResponseDto> AtualizarMinhaFotoAsync(
        int idUsuario,
        UploadFotoPerfilRequestDto request,
        CancellationToken cancellationToken = default
    );

    Task RemoverMinhaFotoAsync(int idUsuario, CancellationToken cancellationToken = default);

    Task<FotoBinariaUsuarioRespostDto?> ObterFotoPerfilBinariaAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<UsuarioResumoConexaoResponseDto>> ListarSeguidoresAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<UsuarioResumoConexaoResponseDto>> ListarSeguindoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    );

    Task<ResultadoSeguirUsuarioResponseDto> SeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default
    );

    Task<ResultadoSeguirUsuarioResponseDto> DeixarDeSeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default
    );

    Task<PerfilPublicoUsuarioResponseDto> ObterPerfilPublicoAsync(
        string identificador,
        int? idUsuarioVisitante = null,
        CancellationToken cancellationToken = default
    );
}
