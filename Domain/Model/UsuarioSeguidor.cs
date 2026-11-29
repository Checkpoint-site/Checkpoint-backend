namespace Domain.Model;

public class UsuarioSeguidor
{
    public int IdSeguidor { get; set; }
    public int IdSeguido { get; set; }
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
}
