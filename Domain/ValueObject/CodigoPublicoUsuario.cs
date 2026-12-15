using System.Security.Cryptography;

namespace Domain.ValueObject;

/// <summary>
/// Identificador público e opaco do usuário, usado em URLs no lugar do Id sequencial
/// para impedir enumeração de perfis.
/// </summary>
public static class CodigoPublicoUsuario
{
    public const int Tamanho = 12;
    private const string Alfabeto =
        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public static string Gerar() => RandomNumberGenerator.GetString(Alfabeto, Tamanho);

    public static bool EhValido(string? codigo) =>
        !string.IsNullOrEmpty(codigo)
        && codigo.Length == Tamanho
        && codigo.All(c => Alfabeto.Contains(c));
}
