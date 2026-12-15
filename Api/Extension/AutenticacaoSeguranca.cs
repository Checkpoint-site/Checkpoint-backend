using System.Security.Claims;
using System.Text;
using Domain.Interfaces.Repository;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Api.Extension;

public static class AutenticacaoSeguranca
{
    public static IServiceCollection AddAutenticacaoSeguranca(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        string? jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
            ?? Environment.GetEnvironmentVariable("Token__Secret")
            ?? (
                configuration["Token:Secret"] != "TOKEN_SECRET"
                    ? configuration["Token:Secret"]
                    : null
            )
            ?? Environment.GetEnvironmentVariable("TOKEN_SECRET");

        if (string.IsNullOrWhiteSpace(jwtSecretKey))
        {
            throw new InvalidOperationException("A chave secreta do JWT não foi configurada.");
        }

        if (jwtSecretKey.Length < 32)
        {
            throw new InvalidOperationException(
                "A chave secreta do JWT deve ter pelo menos 32 caracteres."
            );
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSecretKey)
                    ),
                    ClockSkew = TimeSpan.Zero,
                    RoleClaimType = "role",
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidarContaAtivaAsync,
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";

                        string mensagemErro = context.AuthenticateFailure switch
                        {
                            SecurityTokenExpiredException => "O token expirou.",
                            SecurityTokenInvalidSignatureException =>
                                "Assinatura do token inválida.",
                            ContaInativaException => ContaInativaException.Mensagem,
                            ContaSuspensaException suspensa => suspensa.Message,
                            not null => "Falha na autenticação do token.",
                            null => "Token de autenticação não fornecido.",
                        };

                        var payload = new
                        {
                            status = StatusCodes.Status401Unauthorized,
                            erro = "NaoAutorizado",
                            mensagem = mensagemErro,
                        };

                        await context.Response.WriteAsJsonAsync(payload);
                    },
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/json";

                        var payload = new
                        {
                            status = StatusCodes.Status403Forbidden,
                            erro = "AcessoProibido",
                            mensagem = "Você não possui permissão para acessar este recurso.",
                        };

                        await context.Response.WriteAsJsonAsync(payload);
                    },
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminPolicy", policy => policy.RequireRole("Admin"));

            options.AddPolicy("ModeradorPolicy", policy =>
                policy.RequireRole("Moderador", "Admin")
            );

            options.AddPolicy("UsuarioRegularPolicy", policy =>
                policy.RequireRole("Regular", "Moderador", "Admin")
            );
        });

        return services;
    }

    /// <summary>
    /// Confere a conta no banco a cada requisição autenticada:
    /// - conta excluída ou inexistente: token rejeitado;
    /// - conta com penalidade ativa: token rejeitado até o fim do prazo;
    /// - perfil alterado (ex.: moderador rebaixado): a role do token é trocada pela atual,
    ///   para que as policies não dependam de um JWT emitido antes da mudança.
    /// </summary>
    public static async Task ValidarContaAtivaAsync(TokenValidatedContext context)
    {
        var valorSub = context.Principal?.FindFirst("sub")?.Value;
        if (!int.TryParse(valorSub, out var idUsuario) || idUsuario <= 0)
        {
            context.Fail(new ContaInativaException());
            return;
        }

        var repository = context.HttpContext.RequestServices.GetRequiredService<IContaRepository>();
        var situacao = await repository.ObterSituacaoAsync(
            idUsuario,
            context.HttpContext.RequestAborted
        );

        if (situacao is null)
        {
            context.Fail(new ContaInativaException());
            return;
        }

        if (situacao.SuspensoAte.HasValue && situacao.SuspensoAte.Value > DateTime.UtcNow)
        {
            context.Fail(new ContaSuspensaException(situacao.SuspensoAte.Value));
            return;
        }

        var roleAtual = situacao.TipoPerfil.ToString();
        var principal = context.Principal!;
        if (principal.FindFirst("role")?.Value != roleAtual)
        {
            var identidadeOriginal = principal.Identities.First();
            var claims = identidadeOriginal
                .Claims.Where(c => c.Type != "role")
                .Append(new Claim("role", roleAtual));

            context.Principal = new ClaimsPrincipal(
                new ClaimsIdentity(
                    claims,
                    identidadeOriginal.AuthenticationType,
                    identidadeOriginal.NameClaimType,
                    "role"
                )
            );
        }
    }

    public sealed class ContaInativaException() : Exception(Mensagem)
    {
        public const string Mensagem = "Esta conta foi excluída ou não existe mais.";
    }

    public sealed class ContaSuspensaException(DateTime suspensoAteUtc)
        : Exception($"Sua conta está suspensa até {suspensoAteUtc:dd/MM/yyyy 'às' HH:mm} (UTC).")
    {
        public DateTime SuspensoAteUtc { get; } = suspensoAteUtc;
    }
}
