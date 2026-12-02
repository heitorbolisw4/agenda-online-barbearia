using System.Security.Claims;
using Agenda.Application;
using Agenda.Domain;
using Agenda.Domain.Enum;

namespace Agenda.Web.Endpoints;

public record CriarAgendamentoRequest(Guid ProfissionalId, Guid ServicoId, DateTimeOffset Inicio, string ClienteNome, string ClienteTelefone);

public record AgendamentoResponse(Guid Id, Guid ProfissionalId, Guid ServicoId, string ServicoNome, DateTimeOffset Inicio, DateTimeOffset Fim, string ClienteNome, string Status)
{
    public static AgendamentoResponse De(Agendamento a)
        => new(a.Id, a.ProfissionalId, a.ServicoId, a.ServicoNome, a.Inicio, a.Fim, a.ClienteNome, a.Status.ToString());
}

// Reserva pública: igual à AgendamentoResponse + o token do link privado.
// É a única vez que o token sai da API; depois disso só o hash existe no banco.
public record ReservaCriadaResponse(Guid Id, Guid ProfissionalId, Guid ServicoId, string ServicoNome, DateTimeOffset Inicio, DateTimeOffset Fim, string ClienteNome, string Status, string Token);

// O que o cliente vê pelo link. Sem telefone e sem Id: o link pode ser repassado.
public record ReservaClienteResponse(Guid ProfissionalId, string ServicoNome, DateTimeOffset Inicio, DateTimeOffset Fim, string ClienteNome, string Status, string? MotivoCancelamento, bool PodeCancelar);

// Reserva interna: o barbeiro vem do token, então o corpo não traz ProfissionalId.
public record CriarReservaInternaRequest(Guid ServicoId, DateTimeOffset Inicio, string ClienteNome, string ClienteTelefone);

public record CancelarAgendamentoRequest(string? Motivo);

// Visão do barbeiro: inclui o telefone para ele chamar o cliente.
public record ItemAgendaResponse(Guid Id, string ServicoNome, DateTimeOffset Inicio, DateTimeOffset Fim, string ClienteNome, string ClienteTelefone, string Status, string Origem, string? MotivoCancelamento);

public static class AgendamentoEndpoints
{
    public static IEndpointRouteBuilder MapAgendamentos(this IEndpointRouteBuilder app)
    {
        app.MapPost("/agendamentos", Criar);
        app.MapPost("/agendamentos/{id:guid}/cancelar", Cancelar).RequireAuthorization();
        // Link privado do cliente: sem login, o token na URL é a autorização.
        app.MapGet("/reservas/{token}", VerPorLink);
        app.MapPost("/reservas/{token}/cancelar", CancelarPorLink);
        app.MapPost("/agendamentos/{id:guid}/concluir", Concluir).RequireAuthorization();
        app.MapGet("/minha-agenda", AgendaDoDia).RequireAuthorization();
        app.MapPost("/minha-agenda/reservas", CriarInterna).RequireAuthorization();
        return app;
    }

    public static async Task<IResult> Criar(CriarAgendamentoRequest req, CriarAgendamento criar)
    {
        if (req.ProfissionalId == Guid.Empty || req.ServicoId == Guid.Empty)
        {
            return Results.BadRequest("Todos os dados devem ser preenchidos!");
        }

        var (a, token) = await criar.Executar(req.ProfissionalId, req.ServicoId, req.Inicio, req.ClienteNome, req.ClienteTelefone);

        return Results.Created($"/agendamentos/{a.Id}", new ReservaCriadaResponse(
            a.Id, a.ProfissionalId, a.ServicoId, a.ServicoNome, a.Inicio, a.Fim, a.ClienteNome, a.Status.ToString(), token));
    }

    // Cliente ligou ou chegou na barbearia: o barbeiro reserva pelo painel.
    // Mesma regra da reserva pública (horário livre + trava EXCLUDE → 409), só muda a origem.
    public static async Task<IResult> CriarInterna(CriarReservaInternaRequest req, CriarAgendamento criar, ClaimsPrincipal usuario)
    {
        if(!Guid.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var profissionalId))
        {
            return Results.Unauthorized();
        }
        if (req.ServicoId == Guid.Empty)
        {
            return Results.BadRequest("Todos os dados devem ser preenchidos!");
        }

        // O token também é gerado aqui, mas o painel não usa: a resposta segue sem ele.
        var (a, _) = await criar.Executar(profissionalId, req.ServicoId, req.Inicio, req.ClienteNome, req.ClienteTelefone, Origem.Interno);

        return Results.Created($"/agendamentos/{a.Id}", AgendamentoResponse.De(a));
    }

    public static async Task<IResult> Cancelar(Guid id, CancelarAgendamentoRequest? req, CancelarAgendamento cancelar, ClaimsPrincipal usuario)
    {
        if(!Guid.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var profissionalId))
        {
            return Results.Unauthorized();
        }
        // Sem corpo ou sem motivo: o Domain recusa e a API responde 422.
        var a = await cancelar.Executar(id, profissionalId, req?.Motivo ?? "");
        return Results.Ok(AgendamentoResponse.De(a));
    }
    public static async Task<IResult> VerPorLink(string token, ReservaPorLink link)
    {
        var a = await link.Obter(token);
        return Results.Ok(ParaCliente(a, link));
    }

    // Cancelar de novo (ou depois do horário) cai no Domain e vira 422.
    public static async Task<IResult> CancelarPorLink(string token, ReservaPorLink link)
    {
        var a = await link.Cancelar(token);
        return Results.Ok(ParaCliente(a, link));
    }

    private static ReservaClienteResponse ParaCliente(Agendamento a, ReservaPorLink link)
        => new(a.ProfissionalId, a.ServicoNome, a.Inicio, a.Fim, a.ClienteNome, a.Status.ToString(), a.MotivoCancelamento, link.PodeCancelar(a));

    public static async Task<IResult> Concluir(Guid id, ConcluirAgendamento concluir, ClaimsPrincipal usuario)
    {
        if(!Guid.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var profissionalId))
        {
            return Results.Unauthorized();
        }
        var a = await concluir.Executar(id, profissionalId);
        return Results.Ok(AgendamentoResponse.De(a));
    }



    public static async Task<IResult> AgendaDoDia(ClaimsPrincipal usuario, DateOnly data, ListarAgendaDoDia listar, bool incluirCancelados = false)
    {
        if(!Guid.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var profissionalId))
        {
            return Results.Unauthorized();
        }
        
        var agenda = await listar.Executar(profissionalId, data, incluirCancelados);
        return Results.Ok(agenda.Select(a => new ItemAgendaResponse(
            a.Id, a.ServicoNome, a.Inicio, a.Fim, a.ClienteNome, a.ClienteTelefone, a.Status.ToString(), a.Origem.ToString(), a.MotivoCancelamento)));
    }
}
