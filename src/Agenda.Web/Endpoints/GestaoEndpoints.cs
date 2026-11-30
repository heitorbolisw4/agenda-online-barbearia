using Agenda.Application;
using Agenda.Application.Interface;
using Agenda.Domain;

namespace Agenda.Web.Endpoints;

public record ServicoGestaoResponse(Guid Id, string Nome, int DuracaoMin, bool Ativo)
{
    public static ServicoGestaoResponse De(Servico s) => new(s.Id, s.Nome, s.DuracaoMin, s.Ativo);
};

public record ServicoRequest(string Nome, int DuracaoMin);

public static class GestaoEndpoints
{
    public static IEndpointRouteBuilder MapGestao( this IEndpointRouteBuilder app)
    {
        var gestao = app.MapGroup("/gestao").RequireAuthorization( p => p.RequireRole("Proprietario"));
        gestao.MapGet("/servicos", Listar);
        gestao.MapPost("/servicos", Criar);
        gestao.MapPut("/servicos/{id:Guid}", Editar);
        gestao.MapPost("/servicos/{id:Guid}/ativar", Ativar);
        gestao.MapPost("/servicos/{id:Guid}/desativar", Desativar);
        return gestao;
    }

    public static async Task<IResult> Criar(ServicoRequest request, GestaoServicos gestao)
    {
        var s = await gestao.Criar(request.Nome, request.DuracaoMin);
        return Results.Created($"/gestao/servicos/{s.Id}", ServicoGestaoResponse.De(s));
    }

    public static async Task<IResult> Editar(Guid id, ServicoRequest request, GestaoServicos gestao)
    {
        var s = await gestao.Editar(id, request.Nome, request.DuracaoMin);
        return Results.Ok(ServicoGestaoResponse.De(s));
    }

    public static async Task<IResult> Listar(IServicoRepositorio repo)
    {
        var servicos = await repo.ListarServicos();
        return Results.Ok(servicos.Select(ServicoGestaoResponse.De));
    }

    public static async Task<IResult> Ativar(Guid id, GestaoServicos gestao)
    {
        var s = await gestao.Ativar(id);
        return Results.Ok(ServicoGestaoResponse.De(s));
    }
    public static async Task<IResult> Desativar(Guid id, GestaoServicos gestao)
    {
        var s = await gestao.Desativar(id);
        return Results.Ok(ServicoGestaoResponse.De(s));
    }
}