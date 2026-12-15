namespace Domain.Interfaces.Repository;

public interface IEmailBanidoRepository
{
    Task<bool> EstaBanidoAsync(string email, CancellationToken cancellationToken = default);

    Task BanirAsync(
        string email,
        int? idUsuarioBanido,
        int idAdmin,
        string motivo,
        CancellationToken cancellationToken = default
    );
}
