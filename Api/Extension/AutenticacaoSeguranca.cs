using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Api.Extension;

public static class AutenticacaoSeguranca
{
    public static IServiceCollection AddAutenticacaoSeguranca(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
            ?? Environment.GetEnvironmentVariable("Token__Secret")
            ?? (configuration["Token:Secret"] != "TOKEN_SECRET" ? configuration["Token:Secret"] : null)
            ?? Environment.GetEnvironmentVariable("TOKEN_SECRET");

        if (string.IsNullOrWhiteSpace(jwtSecretKey))
        {
            throw new InvalidOperationException("A chave secreta do JWT não foi configurada.");
        }

        if (jwtSecretKey.Length < 32)
        {
            throw new InvalidOperationException("A chave secreta do JWT deve ter pelo menos 32 caracteres.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
                    ClockSkew = TimeSpan.Zero,
                    RoleClaimType = "role"
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";

                        string mensagemErro = context.AuthenticateFailure switch
                        {
                            SecurityTokenExpiredException => "O token expirou.",
                            SecurityTokenInvalidSignatureException => "Assinatura do token inválida.",
                            not null => "Falha na autenticação do token.",
                            null => "Token de autenticação não fornecido."
                        };

                        var payload = new
                        {
                            status = StatusCodes.Status401Unauthorized,
                            erro = "NaoAutorizado",
                            mensagem = mensagemErro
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
                            mensagem = "Você não possui permissão para acessar este recurso."
                        };

                        await context.Response.WriteAsJsonAsync(payload);
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminPolicy", policy =>
                policy.RequireRole("Admin"));

            options.AddPolicy("ModeradorPolicy", policy =>
                policy.RequireRole("Moderador", "Admin"));

            options.AddPolicy("UsuarioRegularPolicy", policy =>
                policy.RequireRole("Regular", "Moderador", "Admin"));
        });

        return services;
    }
}
