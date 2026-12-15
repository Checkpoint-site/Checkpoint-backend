namespace Domain.Enum;

public enum TipoNotificacao
{
    CurtidaPost = 1,
    ComentarioPost = 2,
    CurtidaComentario = 3,
    SolicitacaoModeradorPrimeiraAprovacao = 4,
    SolicitacaoModeradorAprovada = 5,
    SolicitacaoModeradorRecusada = 6,
    ModeradorRebaixado = 7,
    SpoilerAlteradoNoPost = 8,
    NovaSolicitacaoModerador = 9,
    PromocaoJogo = 10,
    NovoSeguidor = 11,
    AcaoModeracaoRegistrada = 12,
    PostRemovidoPorModeracao = 13,
    ComentarioRemovidoPorModeracao = 14,
    SpoilerAlteradoNoComentario = 15,
    ContaSuspensa = 16,
    SuspensaoRemovida = 17,
    NovaDenuncia = 18,
    DenunciaAnalisada = 19,
}
