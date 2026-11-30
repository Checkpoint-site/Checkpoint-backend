namespace Domain.Model;

/// <summary>
/// E-mail impedido de criar conta ou de ser usado numa troca de e-mail.
/// </summary>
public class EmailBanido
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public int? IdUsuarioBanido { get; set; }
    public required int IdAdmin { get; set; }
    public required string Motivo { get; set; }
    public required DateTime DataCriacao { get; set; }
}
