using Agenda.Application.Interface;
using Agenda.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Infrastructure.Persistence;


public class ProfissionalRepositorio(AgendaDbContext db) : IProfissionalRepositorio
{
    public Task<Profissional?> BuscarPorId(Guid profissionalId)
    {
        return db.Profissionais.FirstOrDefaultAsync(p => p.Id == profissionalId);
    }

    public void Adicionar(Profissional profissional)
    {
        db.Profissionais.Add(profissional);
    }

    public Task<List<Profissional>> ListarProfissionais()
    {
        return db.Profissionais.OrderBy( p => p.Nome ).ToListAsync();
    }

    public Task<bool> LoginExiste(string login)
    {
        return db.Profissionais.AnyAsync( p => p.Login == login );
    }

    public async Task Salvar()
    {
        await db.SaveChangesAsync();
    }

    public void AdicionarExpediente(PeriodoExpediente expediente)
    {
        db.Expedientes.Add(expediente);

    }
}