using Agenda.Application.Exceptions;
using Agenda.Domain;
using Agenda.Domain.Enum;
using Agenda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Agenda.Integration.Tests;

// Sobe um PostgreSQL de verdade num container (precisa do Docker rodando),
// aplica as migrações e testa a trava EXCLUDE contra reserva dupla.
// Os testes de Domain/Application usam fakes e não pegam esse caso:
// a garantia está no banco, então o teste tem que ir até o banco.
public class ConcorrenciaReservaTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = NovoContexto();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    // Cada "cliente" ganha o próprio DbContext, como cada requisição HTTP na API.
    private AgendaDbContext NovoContexto() =>
        new(new DbContextOptionsBuilder<AgendaDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options);

    private static readonly DateTimeOffset Inicio = new(2026, 12, 3, 10, 0, 0, TimeSpan.FromHours(-3));

    private static Agendamento NovaReserva(Guid profissionalId, DateTimeOffset inicio, string cliente = "Cliente Teste") =>
        Agendamento.Criar(profissionalId, Guid.NewGuid(), "Corte", 30, cliente, "34999998888", inicio, Origem.Web);

    [Fact]
    public async Task Vinte_reservas_simultaneas_no_mesmo_horario_so_uma_grava()
    {
        var profissionalId = Guid.NewGuid();
        const int clientes = 20;

        // Portão: todas as tarefas esperam aqui e saem juntas, para baterem no banco ao mesmo tempo.
        var largada = new TaskCompletionSource();
        var tentativas = Enumerable.Range(0, clientes).Select(async _ =>
        {
            await largada.Task;
            await using var db = NovoContexto();
            try
            {
                await new AgendamentoEscrita(db).AdicionarAgendamento(NovaReserva(profissionalId, Inicio));
                return true;
            }
            catch (ConflictException)
            {
                return false;
            }
        }).ToList();

        largada.SetResult();
        var resultados = await Task.WhenAll(tentativas);

        Assert.Equal(1, resultados.Count(gravou => gravou));
        Assert.Equal(clientes - 1, resultados.Count(gravou => !gravou));

        await using var conferencia = NovoContexto();
        Assert.Equal(1, await conferencia.Agendamentos.CountAsync(a => a.ProfissionalId == profissionalId));
    }

    [Fact]
    public async Task Horario_sobreposto_com_outro_barbeiro_grava_normal()
    {
        await using var db = NovoContexto();
        var escrita = new AgendamentoEscrita(db);

        await escrita.AdicionarAgendamento(NovaReserva(Guid.NewGuid(), Inicio));
        await escrita.AdicionarAgendamento(NovaReserva(Guid.NewGuid(), Inicio));

        Assert.Equal(2, await db.Agendamentos.CountAsync());
    }

    [Fact]
    public async Task Reserva_que_comeca_quando_a_outra_termina_grava_normal()
    {
        // Intervalo [início, fim): 10:00-10:30 e 10:30-11:00 não colidem.
        var profissionalId = Guid.NewGuid();
        await using var db = NovoContexto();
        var escrita = new AgendamentoEscrita(db);

        await escrita.AdicionarAgendamento(NovaReserva(profissionalId, Inicio));
        await escrita.AdicionarAgendamento(NovaReserva(profissionalId, Inicio.AddMinutes(30)));

        Assert.Equal(2, await db.Agendamentos.CountAsync());
    }

    [Fact]
    public async Task Reserva_cancelada_libera_o_horario()
    {
        var profissionalId = Guid.NewGuid();
        await using var db = NovoContexto();
        var escrita = new AgendamentoEscrita(db);

        var primeira = NovaReserva(profissionalId, Inicio);
        await escrita.AdicionarAgendamento(primeira);
        primeira.Cancelar();
        await escrita.Salvar();

        // A trava ignora status Cancelado (WHERE "Status" <> 'Cancelado').
        await escrita.AdicionarAgendamento(NovaReserva(profissionalId, Inicio, "Outro Cliente"));

        Assert.Equal(2, await db.Agendamentos.CountAsync());
    }
}
