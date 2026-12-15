namespace Domain.Enum;

public enum StatusSolicitacaoModerador
{
    Pendente = 1,
    AguardandoSegundaAprovacao = 2,
    Aprovada = 3,
    Recusada = 4,
    Cancelada = 5,

    /// <summary>Foi aprovada, mas um administrador tirou o jogador da moderação depois.</summary>
    Revogada = 6,
}
