namespace Domain.Model;

public class FotoPerfilUsuario
{
    public int IdUsuario { get; set; }
    public required byte[] Dados { get; set; }
    public required string ContentType { get; set; }
    public int TamanhoBytes { get; set; }
    public DateTime DataAtualizacao { get; set; } = DateTime.UtcNow;
}
