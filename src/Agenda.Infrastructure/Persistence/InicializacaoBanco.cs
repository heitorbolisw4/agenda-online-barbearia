using Agenda.Domain;
using Agenda.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Infrastructure.Persistence;

// Dados do primeiro proprietário, vindos de variável de ambiente (nunca do repositório).
public record ProprietarioInicial(string Nome, string Login, string Senha);

// Roda toda vez que a API sobe, em qualquer ambiente.
// 1. Aplica as migrações pendentes: a VPS não tem o SDK, então não dá para rodar "dotnet ef" lá.
// 2. Se ainda não existe proprietário, cria o primeiro. Sem ele ninguém entra na gestão.
public static class InicializacaoBanco
{
    // Devolve true se criou o proprietário agora.
    public static async Task<bool> Executar(AgendaDbContext db, ProprietarioInicial? proprietario)
    {
        await db.Database.MigrateAsync();

        // Variável vazia (comum no .env depois que o dono já foi criado) conta como "não configurado".
        if (proprietario is null || string.IsNullOrWhiteSpace(proprietario.Login)
            || await db.Profissionais.AnyAsync(p => p.Papel == PapelUser.Proprietario))
        {
            return false;
        }

        if (proprietario.Senha.Length < 8)
        {
            throw new InvalidOperationException("ProprietarioInicial:Senha precisa de pelo menos 8 caracteres.");
        }

        var hash = BCrypt.Net.BCrypt.HashPassword(proprietario.Senha);
        var dono = Profissional.Criar(proprietario.Nome, proprietario.Login, hash, PapelUser.Proprietario);
        db.Profissionais.Add(dono);

        // O dono também atende: mesmo expediente padrão dos barbeiros (seg a sáb, 09:00 às 20:00).
        for (var dia = DayOfWeek.Monday; dia <= DayOfWeek.Saturday; dia++)
        {
            db.Expedientes.Add(PeriodoExpediente.Criar(dono.Id, dia, new TimeOnly(9, 0), new TimeOnly(20, 0)));
        }

        await db.SaveChangesAsync();
        return true;
    }
}
