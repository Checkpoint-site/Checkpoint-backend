using Domain.Dtos.Denuncias.Commands;
using Domain.Dtos.Denuncias.Respost;
using Domain.Enum;
using Domain.Model;

namespace Domain.Interfaces.Repository;

public interface IDenunciaRepository
{
    Task<DenunciaRespostDto> CriarAsync(
        CriarDenunciaCommandDto command,
        CancellationToken cancellationToken = default
    );

    Task<bool> ExisteDenunciaPendenteAsync(
        int idUsuarioDenunciante,
        TipoAlvoDenuncia tipoAlvo,
        int? idPost,
        int? idComentario,
        int? idUsuarioAlvo,
        CancellationToken cancellationToken = default
    );

    Task<Denuncia?> ObterPorIdAsync(int idDenuncia, CancellationToken cancellationToken = default);

    Task<DenunciaRespostDto?> ObterDetalhePorIdAsync(
        int idDenuncia,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<DenunciaRespostDto>> ListarAsync(
        StatusDenuncia? status = null,
        TipoAlvoDenuncia? tipoAlvo = null,
        int limite = 50,
        CancellationToken cancellationToken = default
    );

    Task<int> ContarPendentesAsync(CancellationToken cancellationToken = default);

    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
