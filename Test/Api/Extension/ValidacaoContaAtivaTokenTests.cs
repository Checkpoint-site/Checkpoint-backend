using System.Security.Claims;
using Api.Extension;
using Domain.Dtos.Conta.Respost;
using Domain.Interfaces.Repository;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Api.Extension;

public class ValidacaoContaAtivaTokenTests
{
    private sealed class FakeContaRepository(params int[] idsAtivos) : IContaRepository
    {
        public Task<bool> ContaAtivaAsync(int idUsuario, CancellationToken cancellationToken = default) =>
            Task.FromResult(idsAtivos.Contains(idUsuario));

        public Task<CredenciaisContaRespostDto?> ObterCredenciaisAsync(int idUsuario, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> EmailEmUsoAsync(string email, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AtualizarSenhaAsync(int idUsuario, string senhaHash, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> AtualizarEmailAsync(int idUsuario, string novoEmail, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task MarcarContaDeletadaAsync(int idUsuario, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private static TokenValidatedContext CriarContexto(string? sub, params int[] idsAtivos)
    {
        var services = new ServiceCollection()
            .AddSingleton<IContaRepository>(new FakeContaRepository(idsAtivos))
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        var esquema = new AuthenticationScheme(
            JwtBearerDefaults.AuthenticationScheme,
            null,
            typeof(JwtBearerHandler));

        var claims = sub is null ? [] : new[] { new Claim("sub", sub) };

        return new TokenValidatedContext(httpContext, esquema, new JwtBearerOptions())
        {
            Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"))
        };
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
