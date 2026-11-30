namespace Domain.Interfaces.Services;

public interface ISteamClassificacaoAppService
{
    /// <summary>
    /// Retorna o tipo do app na Steam ("game", "dlc", "music", "demo"...),
    /// ou null quando a Steam não reconhece o app.
    /// </summary>
    Task<string?> ObterTipoAppAsync(int steamAppId, CancellationToken cancellationToken = default);
}
