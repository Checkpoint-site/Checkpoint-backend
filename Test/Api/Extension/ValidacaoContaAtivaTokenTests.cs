using System.Security.Claims;
using Api.Extension;
using Domain.Dtos.Conta.Respost;
using Domain.Enum;
using Domain.Interfaces.Repository;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Api.Extension;

public class ValidacaoContaAtivaTokenTests
{
    private sealed class FakeContaRepository(Dictionary<int, SituacaoContaRespostDto> contas)
        : IContaRepository
    {
        public Task<SituacaoContaRespostDto?> ObterSituacaoAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(contas.TryGetValue(idUsuario, out var situacao) ? situacao : null);

        public Task<CredenciaisContaRespostDto?> ObterCredenciaisAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<bool> EmailEmUsoAsync(
            string email,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task AtualizarSenhaAsync(
            int idUsuario,
            string senhaHash,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<bool> AtualizarEmailAsync(
            int idUsuario,
            string novoEmail,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task MarcarContaDeletadaAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();
    }

    private static TokenValidatedContext CriarContexto(string? sub, params int[] idsAtivos) =>
        CriarContexto(
            sub,
            "Regular",
            idsAtivos.ToDictionary(
                id => id,
                _ => new SituacaoContaRespostDto { TipoPerfil = TipoPerfilUsuario.Regular }
            )
        );

    private static TokenValidatedContext CriarContexto(
        string? sub,
        string roleNoToken,
        Dictionary<int, SituacaoContaRespostDto> contas
    )
    {
        var services = new ServiceCollection()
            .AddSingleton<IContaRepository>(new FakeContaRepository(contas))
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        var esquema = new AuthenticationScheme(
            JwtBearerDefaults.AuthenticationScheme,
            null,
            typeof(JwtBearerHandler)
        );

        var claims = new List<Claim> { new("role", roleNoToken) };
        if (sub is not null)
        {
            claims.Add(new Claim("sub", sub));
        }

        return new TokenValidatedContext(httpContext, esquema, new JwtBearerOptions())
        {
            Principal = new ClaimsPrincipal(
                new ClaimsIdentity(claims, "Bearer", "unique_name", "role")
            ),
        };
    }

    [Fact]
    public async Task TokenDeContaSuspensa_FalhaComDataDoFimDaPenalidade()
    {
        var ate = DateTime.UtcNow.AddDays(3);
        var contexto = CriarContexto(
            "7",
            "Regular",
            new()
            {
                [7] = new SituacaoContaRespostDto
                {
                    TipoPerfil = TipoPerfilUsuario.Regular,
                    SuspensoAte = ate,
                },
            }
        );

        await AutenticacaoSeguranca.ValidarContaAtivaAsync(contexto);

        Assert.NotNull(contexto.Result);
        var falha = Assert.IsType<AutenticacaoSeguranca.ContaSuspensaException>(
            contexto.Result.Failure
        );
        Assert.Contains(ate.ToString("dd/MM/yyyy"), falha.Message);
    }

    [Fact]
    public async Task SuspensaoJaVencida_NaoBloqueia()
    {
        var contexto = CriarContexto(
            "7",
            "Regular",
            new()
            {
                [7] = new SituacaoContaRespostDto
                {
                    TipoPerfil = TipoPerfilUsuario.Regular,
                    SuspensoAte = DateTime.UtcNow.AddMinutes(-1),
                },
            }
        );

        await AutenticacaoSeguranca.ValidarContaAtivaAsync(contexto);

        Assert.Null(contexto.Result);
    }

    [Fact]
    public async Task ModeradorRebaixado_TokenAntigoPassaATerRoleRegular()
    {
        var contexto = CriarContexto(
            "7",
            "Moderador",
            new() { [7] = new SituacaoContaRespostDto { TipoPerfil = TipoPerfilUsuario.Regular } }
        );

        await AutenticacaoSeguranca.ValidarContaAtivaAsync(contexto);

        Assert.Null(contexto.Result);
        Assert.Equal("Regular", contexto.Principal!.FindFirst("role")!.Value);
        Assert.False(contexto.Principal.IsInRole("Moderador"));
        Assert.Equal("7", contexto.Principal.FindFirst("sub")!.Value);
    }

    [Fact]
    public async Task TokenDeContaAtiva_ContinuaValido()
    {
        var contexto = CriarContexto("7", 7);

        await AutenticacaoSeguranca.ValidarContaAtivaAsync(contexto);

        Assert.Null(contexto.Result);
    }

    [Fact]
    public async Task TokenDeContaExcluida_FalhaAutenticacao()
    {
        var contexto = CriarContexto("7");

        await AutenticacaoSeguranca.ValidarContaAtivaAsync(contexto);

        Assert.NotNull(contexto.Result);
        Assert.False(contexto.Result.Succeeded);
        Assert.IsType<AutenticacaoSeguranca.ContaInativaException>(contexto.Result.Failure);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    public async Task TokenSemIdentificadorValido_FalhaAutenticacao(string? sub)
    {
        var contexto = CriarContexto(sub, 7);

        await AutenticacaoSeguranca.ValidarContaAtivaAsync(contexto);

        Assert.NotNull(contexto.Result);
        Assert.False(contexto.Result.Succeeded);
    }
}
