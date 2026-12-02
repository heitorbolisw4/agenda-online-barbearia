using Agenda.Domain;
using Agenda.Domain.Enum;
using Agenda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Testcontainers.PostgreSql;

namespace Agenda.Integration.Tests;

// Link privado do cliente contra um PostgreSQL de verdade:
// a migração com reservas antigas e a busca pelo hash do token.
public class LinkPrivadoReservaTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private AgendaDbContext NovoContexto() =>
        new(new DbContextOptionsBuilder<AgendaDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options);

    private static Agendamento NovaReserva(int hora) =>
        Agendamento.Criar(Guid.NewGuid(), Guid.NewGuid(), "Corte", 30, "Cliente Teste", "34999998888",
            new DateTimeOffset(2026, 12, 3, hora, 0, 0, TimeSpan.FromHours(-3)), Origem.Web);

    [Fact]
    public async Task Migracao_com_reservas_antigas_sem_token_nao_quebra_o_indice_unico()
    {
        await using var db = NovoContexto();
        var migrador = db.GetService<IMigrator>();

        // Banco como estava em produção antes deste PR: duas reservas com TokenHash = ''.
        await migrador.MigrateAsync("20261202172225_MotivoCancelamento");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Agendamentos" ("Id","Codigo","ProfissionalId","ServicoId","ServicoNome","DuracaoMin","Inicio","Fim","ClienteNome","ClienteTelefone","Status","Origem","TokenHash","ChaveIdempotencia")
            VALUES (gen_random_uuid(),'',gen_random_uuid(),gen_random_uuid(),'Corte',30,'2026-12-01 12:00+00','2026-12-01 12:30+00','Antigo Um','34999998888','Confirmado','Web','',gen_random_uuid()),
                   (gen_random_uuid(),'',gen_random_uuid(),gen_random_uuid(),'Corte',30,'2026-12-01 13:00+00','2026-12-01 13:30+00','Antigo Dois','34999998888','Confirmado','Web','',gen_random_uuid());
            """);

        await migrador.MigrateAsync();

        Assert.Equal(2, await db.Agendamentos.CountAsync(a => a.TokenHash == null));
    }

    [Fact]
    public async Task Reserva_com_token_e_achada_pelo_hash_e_sem_token_convive()
    {
        await using (var db = NovoContexto())
        {
            await db.Database.MigrateAsync();
        }

        var comLink = NovaReserva(10);
        var token = comLink.GerarTokenAcesso();
        await using (var db = NovoContexto())
        {
            var escrita = new AgendamentoEscrita(db);
            await escrita.AdicionarAgendamento(comLink);
            // Duas reservas sem token (como as do painel antigo): NULL não conflita com NULL.
            await escrita.AdicionarAgendamento(NovaReserva(11));
            await escrita.AdicionarAgendamento(NovaReserva(12));
        }

        await using var leitura = NovoContexto();
        var achada = await new AgendamentoEscrita(leitura).ObterPorTokenHash(Agendamento.HashDoToken(token));

        Assert.NotNull(achada);
        Assert.Equal(comLink.Id, achada.Id);
        // O token puro não aparece em lugar nenhum do banco.
        Assert.False(await leitura.Agendamentos.AnyAsync(a => a.TokenHash == token));
    }
}
