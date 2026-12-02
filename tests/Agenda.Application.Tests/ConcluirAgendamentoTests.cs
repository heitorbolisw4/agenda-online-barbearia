
using Agenda.Domain;
using Agenda.Domain.Enum;
using Agenda.Domain.Exceptions;

namespace Agenda.Application.Tests;


public class ConcluirAgendamentoTests
{
    private static Agendamento NovoAgendamento()
        => Agendamento.Criar(Guid.CreateVersion7(), Guid.CreateVersion7(), "Corte", 30, "Joao", "34999990000",
            new DateTimeOffset(2026, 11, 12, 9, 0, 0, TimeSpan.FromHours(-3)), Origem.Web);
    

    [Fact]
    public async Task Concluir_AgendamentoCancelado_LancaDomainException()
    {
        var escrita = new EscritaFake();
        var agendamento = NovoAgendamento();
        await escrita.AdicionarAgendamento(agendamento);

        var canc = new CancelarAgendamento(escrita);
        await canc.Executar(agendamento.Id, agendamento.ProfissionalId, "Cliente pediu");

        var conc = new ConcluirAgendamento(escrita);

        await Assert.ThrowsAsync<DomainException>(() => conc.Executar(agendamento.Id, agendamento.ProfissionalId));


    }

    [Fact]
    public async Task Concluir_AgendamentoConfirmado_ViraConcluidoESalva()
    {
        var escrita = new EscritaFake();
        var agendamento = NovoAgendamento();
        await escrita.AdicionarAgendamento(agendamento);
        var resultado = await new ConcluirAgendamento(escrita).Executar(agendamento.Id, agendamento.ProfissionalId);

        Assert.Equal(StatusAgendamento.Concluido, resultado.Status);
        Assert.Equal(1, escrita.Salvamentos);
    }
}