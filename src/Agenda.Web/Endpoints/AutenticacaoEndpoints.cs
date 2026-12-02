using Agenda.Application;
using Agenda.Application.Interface;
using Agenda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using static Agenda.Web.DTO.AuthContracts;

namespace Agenda.Web.Endpoints;


public static class AutenticacaoEndpoints
{
    public static IEndpointRouteBuilder MapAutenticacao(this IEndpointRouteBuilder app)
    {
        // Duas travas:
        // - política "login" (Program.cs): no máximo 5 requisições por minuto por IP, freia rajada;
        // - TentativasLogin: 5 senhas erradas bloqueiam o IP por 5 minutos, mesmo que depois venha a senha certa.
        app.MapPost("/login", Login).RequireRateLimiting("login");
        return app;
    }

    public static async Task<IResult> Login(AgendaDbContext db, IAuthService service, ProfissionalLoginRequest request, ITokenService tokenService,
        TentativasLogin tentativas, HttpContext http)
    {
        // Mesmo IP que o limitador usa (já corrigido pelo UseForwardedHeaders atrás do Caddy).
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "sem-ip";
        if (tentativas.EstaBloqueado(ip))
        {
            // Bloqueado: nem confere a senha.
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }

        if(string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Senha))
        {
            return Results.BadRequest("Deve informar todos os dados para o Login");
        }
        var user = await db.Profissionais.FirstOrDefaultAsync(x => x.Login == request.Login);
        if( user is null || !service.Conferir( request.Senha,  user.SenhaHash ) || user.Ativo == false )
        {
            tentativas.RegistrarFalha(ip);
            return Results.Unauthorized();
        }
        tentativas.RegistrarSucesso(ip);
        var token = tokenService.GenerateToken(user);
        return Results.Ok( new {token});
    }
}