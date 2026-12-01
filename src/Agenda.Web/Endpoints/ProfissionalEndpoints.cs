using Agenda.Application;
using Agenda.Application.Interface;
using Agenda.Domain;

namespace Agenda.Web.Endpoints;


public record ProfissionalRequest(string Nome, string Login, string Senha);
public record ProfissionalGestaoResponse(Guid Id, string Nome, string Login, string Papel, bool Ativo)
{
    public static ProfissionalGestaoResponse De(Profissional p) => new (p.Id, p.Nome, p.Login, p.Papel.ToString(), p.Ativo);
}
public static class ProfissionalEndpoints
{
    public static IEndpointRouteBuilder MapProfissional( this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/gestao/profissionais").RequireAuthorization( p => p.RequireRole("Proprietario"));
        group.MapGet("", Listar);
        group.MapPost("", Criar);
        group.MapPost("/{id:Guid}/ativar", Ativar);
        group.MapPost("/{id:Guid}/desativar", Desativar);

        return app;
    }



    public static async Task<IResult> Criar(ProfissionalRequest req, GestaoProfissionais gestao)
    {
        var p = await gestao.Criar(req.Nome, req.Login, req.Senha);
        return Results.Created($"/gestao/profissionais/{p.Id}", ProfissionalGestaoResponse.De(p));
    }


    public static async Task<IResult> Listar(IProfissionalRepositorio repo)
    {
        var profissionais = await repo.ListarProfissionais();
        return Results.Ok(profissionais.Select(ProfissionalGestaoResponse.De));
    }

    public static async Task<IResult> Ativar(Guid id, GestaoProfissionais gestao)
    {
        var p = await gestao.Ativar(id);
        return Results.Ok(ProfissionalGestaoResponse.De(p));
    }
    public static async Task<IResult> Desativar(Guid id, GestaoProfissionais gestao)
    {
        var p = await gestao.Desativar(id);
        return Results.Ok(ProfissionalGestaoResponse.De(p));
    }
}