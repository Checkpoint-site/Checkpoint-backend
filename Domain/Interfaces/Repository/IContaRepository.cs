using Domain.Dtos.Conta.Respost;

namespace Domain.Interfaces.Repository;

public interface IContaRepository
{
    /// <summary>
    /// Indica se o usuário existe e não teve a conta excluída.
    /// </summary>
    Task<bool> ContaAtivaAsync(int idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém as credenciais de uma conta ativa. Contas excluídas retornam null.
    /// </summary>
    Task<CredenciaisContaRespostDto?> ObterCredenciaisAsync(int idUsuario, CancellationToken cancellationToken = default);

    Task<bool> EmailEmUsoAsync(string email, CancellationToken cancellationToken = default);

    Task AtualizarSenhaAsync(int idUsuario, string senhaHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Troca o e-mail da conta ativa. Retorna false se o e-mail já estiver em uso por outra conta.
    /// </summary>
    Task<bool> AtualizarEmailAsync(int idUsuario, string novoEmail, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marca a conta como excluída e libera o e-mail para um novo cadastro.
    /// </summary>
    Task MarcarContaDeletadaAsync(int idUsuario, CancellationToken cancellationToken = default);
}
