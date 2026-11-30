using Agenda.Application.Interface;
using Agenda.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Infrastructure.Persistence;


public class ServicoRepositorio(AgendaDbContext db) : IServicoRepositorio
{
    public void AdicionarNovoServico(Servico servico)
    {
        db.Servicos.Add(servico);
    }

    public Task<Servico?> BuscarPorId(Guid servicoId)
    {
        var servico =  db.Servicos.FirstOrDefaultAsync( s => s.Id == servicoId);
        return servico;
    }

    public Task<List<Servico>> ListarServicos()
    {
        var servicos = db.Servicos.OrderBy(s => s.Nome ).ToListAsync();
        return servicos;
    }

    public async Task Salvar()
    {
        await db.SaveChangesAsync();
    }
}