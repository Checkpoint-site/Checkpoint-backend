using Application.Dtos.Pesquisa.Requests;
using Application.Dtos.Pesquisa.Responses;
using Application.Interfaces;
using Application.Mappers;
using Domain.Dtos.Pesquisa.Commands;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;

namespace Application.Services;

public class PesquisaService(IPesquisaRepository repository) : IPesquisaService
{
    public const int TamanhoMinimoTermo = 2;
    public const int TamanhoMaximoTermo = 100;
    public const int LimitePadrao = 6;
    public const int LimiteMaximo = 20;

    public async Task<PesquisaResponseDto> PesquisarAsync(
        PesquisarRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var termo = ValidarTermo(request.Termo);
        var tipo = ResolverTipo(request.Tipo);
        var limite = Math.Clamp(request.Limite ?? LimitePadrao, 1, LimiteMaximo);

        var command = new PesquisarPorNomeCommandDto { Termo = termo, Limite = limite };

        var jogos = tipo is TipoPesquisaGlobal.Todos or TipoPesquisaGlobal.Jogos
            ? await repository.PesquisarJogosPorNomeAsync(command, cancellationToken)
            : [];

        var usuarios = tipo is TipoPesquisaGlobal.Todos or TipoPesquisaGlobal.Usuarios
            ? await repository.PesquisarUsuariosPorNomeAsync(command, cancellationToken)
            : [];

        return new PesquisaResponseDto
        {
            Termo = termo,
            Tipo = tipo.ToString().ToLowerInvariant(),
            TotalJogos = jogos.Count,
            TotalUsuarios = usuarios.Count,
            Jogos = jogos.Select(j => j.ParaResponse()).ToList(),
            Usuarios = usuarios.Select(u => u.ParaResponse()).ToList(),
        };
    }

    private static string ValidarTermo(string? termo)
    {
        var limpo = (termo ?? string.Empty).Trim();

        if (limpo.Length < TamanhoMinimoTermo || limpo.Length > TamanhoMaximoTermo)
        {
            throw new ValidationException(
                $"O termo pesquisado deve conter entre {TamanhoMinimoTermo} e {TamanhoMaximoTermo} caracteres."
            );
        }

        return limpo;
    }

    private static TipoPesquisaGlobal ResolverTipo(string? tipo)
    {
        if (string.IsNullOrWhiteSpace(tipo))
        {
            return TipoPesquisaGlobal.Todos;
        }

        return tipo.Trim().ToLowerInvariant() switch
        {
            "todos" => TipoPesquisaGlobal.Todos,
            "jogos" or "jogo" => TipoPesquisaGlobal.Jogos,
            "usuarios" or "usuario" or "jogadores" => TipoPesquisaGlobal.Usuarios,
            _ => throw new ValidationException(
                "Tipo de pesquisa inválido. Use 'todos', 'jogos' ou 'usuarios'."
            ),
        };
    }
}
