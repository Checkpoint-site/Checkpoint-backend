using System.Globalization;
using System.Text;
using Domain.Dtos.Usuarios.Commands;
using Domain.Dtos.Usuarios.Respost;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repository;

public class UsuarioPerfilRepository(ApplicationDbContext context) : IUsuarioPerfilRepository
{
    public static string ConstruirRotaFotoPerfil(int idUsuario, DateTime dataAtualizacaoUtc) =>
        $"/api/v1/usuarios/{idUsuario}/foto?v={dataAtualizacaoUtc.Ticks}";

    public async Task<PerfilProprioRespostDto?> ObterMeuPerfilAsync(
        int idUsuario,
        CancellationToken cancellationToken = default)
    {
        var usuario = await context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == idUsuario && !u.ContaDeletada, cancellationToken);

        if (usuario is null)
        {
            return null;
        }

        var seguidoresCount = await ContarSeguidoresAtivosAsync(idUsuario, cancellationToken);
        var seguindoCount = await ContarSeguindoAtivosAsync(idUsuario, cancellationToken);

        return new PerfilProprioRespostDto
        {
            IdUsuario = usuario.Id,
            Nome = usuario.Nome,
            Email = usuario.Email,
            TipoPerfil = usuario.TipoPerfil,
            FotoPerfil = usuario.FotoPerfil,
            BiografiaGamer = usuario.BiografiaGamer,
            QuantidadeSeguidores = seguidoresCount,
            QuantidadeSeguindo = seguindoCount
        };
    }

    public async Task<PerfilProprioRespostDto> AtualizarMeuPerfilAsync(
        AtualizarPerfilUsuarioCommandDto command,
        CancellationToken cancellationToken = default)
    {
        var usuario = await context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == command.IdUsuario && !u.ContaDeletada, cancellationToken)
            ?? throw new NotFoundException("Usuário não encontrado.");

        usuario.Nome = command.Nome.Trim();
        usuario.BiografiaGamer = string.IsNullOrWhiteSpace(command.BiografiaGamer)
            ? null
            : command.BiografiaGamer.Trim();

        await context.SaveChangesAsync(cancellationToken);

        var seguidoresCount = await ContarSeguidoresAtivosAsync(usuario.Id, cancellationToken);
        var seguindoCount = await ContarSeguindoAtivosAsync(usuario.Id, cancellationToken);

        return new PerfilProprioRespostDto
        {
            IdUsuario = usuario.Id,
            Nome = usuario.Nome,
            Email = usuario.Email,
            TipoPerfil = usuario.TipoPerfil,
            FotoPerfil = usuario.FotoPerfil,
            BiografiaGamer = usuario.BiografiaGamer,
            QuantidadeSeguidores = seguidoresCount,
            QuantidadeSeguindo = seguindoCount
        };
    }

    public async Task<string> SalvarFotoPerfilAsync(
        SalvarFotoPerfilCommandDto command,
        CancellationToken cancellationToken = default)
    {
        var usuario = await context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == command.IdUsuario && !u.ContaDeletada, cancellationToken)
            ?? throw new NotFoundException("Usuário não encontrado.");

        var agora = DateTime.UtcNow;
        var fotoExistente = await context.FotosPerfilUsuarios
            .FirstOrDefaultAsync(f => f.IdUsuario == command.IdUsuario, cancellationToken);

        if (fotoExistente is null)
        {
            await context.FotosPerfilUsuarios.AddAsync(new FotoPerfilUsuario
            {
                IdUsuario = command.IdUsuario,
                Dados = command.Dados,
                ContentType = command.ContentType,
                TamanhoBytes = command.Dados.Length,
                DataAtualizacao = agora
            }, cancellationToken);
        }
        else
        {
            fotoExistente.Dados = command.Dados;
            fotoExistente.ContentType = command.ContentType;
            fotoExistente.TamanhoBytes = command.Dados.Length;
            fotoExistente.DataAtualizacao = agora;
        }

        var rotaFoto = ConstruirRotaFotoPerfil(usuario.Id, agora);
        usuario.FotoPerfil = rotaFoto;

        await context.SaveChangesAsync(cancellationToken);
        return rotaFoto;
    }

    public async Task RemoverFotoPerfilAsync(
        int idUsuario,
        CancellationToken cancellationToken = default)
    {
        var usuario = await context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == idUsuario && !u.ContaDeletada, cancellationToken)
            ?? throw new NotFoundException("Usuário não encontrado.");

        var fotoExistente = await context.FotosPerfilUsuarios
            .FirstOrDefaultAsync(f => f.IdUsuario == idUsuario, cancellationToken);

        if (fotoExistente is not null)
        {
            context.FotosPerfilUsuarios.Remove(fotoExistente);
        }

        usuario.FotoPerfil = null;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<FotoBinariaUsuarioRespostDto?> ObterFotoPerfilBinariaAsync(
        int idUsuario,
        CancellationToken cancellationToken = default)
    {
        var usuarioAtivo = await context.Usuarios
            .AsNoTracking()
            .Where(u => u.Id == idUsuario && !u.ContaDeletada)
            .Select(u => new { u.Id, u.FotoPerfil })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuarioAtivo is null)
        {
            return null;
        }

        var fotoBinaria = await context.FotosPerfilUsuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.IdUsuario == idUsuario, cancellationToken);

        if (fotoBinaria is not null && fotoBinaria.Dados.Length > 0)
        {
            return new FotoBinariaUsuarioRespostDto
            {
                IdUsuario = fotoBinaria.IdUsuario,
                Dados = fotoBinaria.Dados,
                ContentType = fotoBinaria.ContentType,
                DataAtualizacao = fotoBinaria.DataAtualizacao
            };
        }

        if (TentarDecodificarDataUrl(usuarioAtivo.FotoPerfil, out var bytesLegado, out var contentTypeLegado))
        {
            return new FotoBinariaUsuarioRespostDto
            {
                IdUsuario = idUsuario,
                Dados = bytesLegado,
                ContentType = contentTypeLegado,
                DataAtualizacao = DateTime.UtcNow
            };
        }

        return null;
    }

    public async Task<IReadOnlyList<UsuarioConexaoRespostDto>> ListarSeguidoresAsync(
        int idUsuario,
        CancellationToken cancellationToken = default)
    {
        return await (
            from rel in context.UsuariosSeguidores.AsNoTracking()
            join seguidor in context.Usuarios.AsNoTracking() on rel.IdSeguidor equals seguidor.Id
            where rel.IdSeguido == idUsuario && !seguidor.ContaDeletada
            orderby rel.DataCriacao descending
            select new UsuarioConexaoRespostDto
            {
                IdUsuario = seguidor.Id,
                Nome = seguidor.Nome,
                FotoPerfil = seguidor.FotoPerfil
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UsuarioConexaoRespostDto>> ListarSeguindoAsync(
        int idUsuario,
        CancellationToken cancellationToken = default)
    {
        return await (
            from rel in context.UsuariosSeguidores.AsNoTracking()
            join seguido in context.Usuarios.AsNoTracking() on rel.IdSeguido equals seguido.Id
            where rel.IdSeguidor == idUsuario && !seguido.ContaDeletada
            orderby rel.DataCriacao descending
            select new UsuarioConexaoRespostDto
            {
                IdUsuario = seguido.Id,
                Nome = seguido.Nome,
                FotoPerfil = seguido.FotoPerfil
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ResultadoSeguirUsuarioRespostDto> SeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default)
    {
        if (idSeguidor == idSeguido)
        {
            throw new ValidationException("Você não pode seguir o próprio perfil.");
        }

        var seguidorExiste = await context.Usuarios
            .AsNoTracking()
            .AnyAsync(u => u.Id == idSeguidor && !u.ContaDeletada, cancellationToken);

        if (!seguidorExiste)
        {
            throw new NotFoundException("Usuário autenticado não encontrado.");
        }

        var alvo = await context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == idSeguido && !u.ContaDeletada, cancellationToken)
            ?? throw new NotFoundException("Jogador alvo não encontrado.");

        var relacaoExistente = await context.UsuariosSeguidores
            .FirstOrDefaultAsync(
                r => r.IdSeguidor == idSeguidor && r.IdSeguido == idSeguido,
                cancellationToken);

        var novaRelacaoCriada = relacaoExistente is null;
        if (novaRelacaoCriada)
        {
            await context.UsuariosSeguidores.AddAsync(new UsuarioSeguidor
            {
                IdSeguidor = idSeguidor,
                IdSeguido = idSeguido,
                DataCriacao = DateTime.UtcNow
            }, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);
        }

        var totalSeguidores = await SincronizarContadoresSeguidoresAsync(alvo, cancellationToken);

        return new ResultadoSeguirUsuarioRespostDto
        {
            IdAlvo = idSeguido,
            Seguindo = true,
            QuantidadeSeguidores = totalSeguidores,
            NovaRelacaoCriada = novaRelacaoCriada
        };
    }

    public async Task<ResultadoSeguirUsuarioRespostDto> DeixarDeSeguirAsync(
        int idSeguidor,
        int idSeguido,
        CancellationToken cancellationToken = default)
    {
        if (idSeguidor == idSeguido)
        {
            throw new ValidationException("Operação inválida para o próprio perfil.");
        }

        var alvo = await context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == idSeguido && !u.ContaDeletada, cancellationToken)
            ?? throw new NotFoundException("Jogador alvo não encontrado.");

        var relacaoExistente = await context.UsuariosSeguidores
            .FirstOrDefaultAsync(
                r => r.IdSeguidor == idSeguidor && r.IdSeguido == idSeguido,
                cancellationToken);

        if (relacaoExistente is not null)
        {
            context.UsuariosSeguidores.Remove(relacaoExistente);
            await context.SaveChangesAsync(cancellationToken);
        }

        var totalSeguidores = await SincronizarContadoresSeguidoresAsync(alvo, cancellationToken);

        return new ResultadoSeguirUsuarioRespostDto
        {
            IdAlvo = idSeguido,
            Seguindo = false,
            QuantidadeSeguidores = totalSeguidores
        };
    }

    public async Task<PerfilPublicoBaseRespostDto?> ObterPerfilPublicoBaseAsync(
        string identificador,
        int? idUsuarioVisitante = null,
        CancellationToken cancellationToken = default)
    {
        var limpo = (identificador ?? string.Empty).Trim().TrimStart('@');
        if (string.IsNullOrWhiteSpace(limpo))
        {
            return null;
        }

        Usuario? usuario = null;

        if (int.TryParse(limpo, out var idNumerico) && idNumerico > 0)
        {
            usuario = await context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == idNumerico && !u.ContaDeletada, cancellationToken);
        }

        if (usuario is null)
        {
            var candidatos = await context.Usuarios
                .AsNoTracking()
                .Where(u => !u.ContaDeletada)
                .ToListAsync(cancellationToken);

            var slugComUnderline = GerarSlugHandle(limpo, incluirUnderline: true);
            var slugCompacto = GerarSlugHandle(limpo, incluirUnderline: false);

            usuario = candidatos.FirstOrDefault(u =>
                string.Equals(u.Nome.Trim(), limpo, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(slugComUnderline) &&
                 string.Equals(GerarSlugHandle(u.Nome, incluirUnderline: true), slugComUnderline, StringComparison.Ordinal)) ||
                (!string.IsNullOrEmpty(slugCompacto) &&
                 string.Equals(GerarSlugHandle(u.Nome, incluirUnderline: false), slugCompacto, StringComparison.Ordinal)));
        }

        if (usuario is null)
        {
            return null;
        }

        var seguidores = await ListarSeguidoresAsync(usuario.Id, cancellationToken);
        var seguindo = await ListarSeguindoAsync(usuario.Id, cancellationToken);

        var seguindoAtualmente = idUsuarioVisitante.HasValue &&
            idUsuarioVisitante.Value != usuario.Id &&
            seguidores.Any(s => s.IdUsuario == idUsuarioVisitante.Value);

        return new PerfilPublicoBaseRespostDto
        {
            IdUsuario = usuario.Id,
            Nome = usuario.Nome,
            FotoPerfil = usuario.FotoPerfil,
            BiografiaGamer = usuario.BiografiaGamer,
            SeguindoAtualmente = seguindoAtualmente,
            Seguidores = seguidores,
            Seguindo = seguindo
        };
    }

    public static bool TentarDecodificarDataUrl(
        string? entrada,
        out byte[] dados,
        out string contentType)
    {
        dados = [];
        contentType = string.Empty;

        if (string.IsNullOrWhiteSpace(entrada))
        {
            return false;
        }

        var texto = entrada.Trim();
        if (!texto.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var indiceVirgula = texto.IndexOf(',');
        if (indiceVirgula <= 5)
        {
            return false;
        }

        var cabecalho = texto[5..indiceVirgula];
        var partesCabecalho = cabecalho.Split(';', StringSplitOptions.RemoveEmptyEntries);
        if (partesCabecalho.Length == 0 || !cabecalho.Contains("base64", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            dados = Convert.FromBase64String(texto[(indiceVirgula + 1)..]);
            contentType = partesCabecalho[0].Trim().ToLowerInvariant();
            return dados.Length > 0;
        }
        catch
        {
            dados = [];
            contentType = string.Empty;
            return false;
        }
    }

    private async Task<int> ContarSeguidoresAtivosAsync(int idUsuario, CancellationToken cancellationToken)
    {
        return await (
            from rel in context.UsuariosSeguidores.AsNoTracking()
            join seguidor in context.Usuarios.AsNoTracking() on rel.IdSeguidor equals seguidor.Id
            where rel.IdSeguido == idUsuario && !seguidor.ContaDeletada
            select rel.IdSeguidor)
            .CountAsync(cancellationToken);
    }

    private async Task<int> ContarSeguindoAtivosAsync(int idUsuario, CancellationToken cancellationToken)
    {
        return await (
            from rel in context.UsuariosSeguidores.AsNoTracking()
            join seguido in context.Usuarios.AsNoTracking() on rel.IdSeguido equals seguido.Id
            where rel.IdSeguidor == idUsuario && !seguido.ContaDeletada
            select rel.IdSeguido)
            .CountAsync(cancellationToken);
    }

    private async Task<int> SincronizarContadoresSeguidoresAsync(
        Usuario alvo,
        CancellationToken cancellationToken)
    {
        var totalSeguidores = await ContarSeguidoresAtivosAsync(alvo.Id, cancellationToken);
        alvo.QuantidadeSeguidores = totalSeguidores;

        var logger = await context.UsuarioLoggers
            .FirstOrDefaultAsync(l => l.IdUsuario == alvo.Id, cancellationToken);

        if (logger is null)
        {
            await context.UsuarioLoggers.AddAsync(new UsuarioLogger
            {
                IdUsuario = alvo.Id,
                QuantidadeSeguidores = (ulong)Math.Max(0, totalSeguidores),
                UltimaAtualizacao = DateTime.UtcNow
            }, cancellationToken);
        }
        else
        {
            logger.QuantidadeSeguidores = (ulong)Math.Max(0, totalSeguidores);
            logger.UltimaAtualizacao = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        return totalSeguidores;
    }

    private static string GerarSlugHandle(string? texto, bool incluirUnderline)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var normalizado = texto.Trim().TrimStart('@').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();

        foreach (var ch in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
            else if (incluirUnderline && ch is ' ' or '_' or '-')
            {
                if (sb.Length > 0 && sb[^1] != '_')
                {
                    sb.Append('_');
                }
            }
        }

        var resultado = sb.ToString().Trim('_');
        var limite = incluirUnderline ? 18 : 32;
        return resultado.Length > limite ? resultado[..limite] : resultado;
    }
}
