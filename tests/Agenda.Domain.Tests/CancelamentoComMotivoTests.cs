using Agenda.Domain.Enum;
using Agenda.Domain.Exceptions;

namespace Agenda.Domain.Tests;

// Arquivo separado de AgendamentoTests para o cancelamento com motivo (RF-20).
public class CancelamentoComMotivoTests
{
    private static Agendamento NovoAgendamento() =>
        Agendamento.Criar(Guid.NewGuid(), Guid.NewGuid(), "Corte", 30, "Jose", "3499999999",
            new DateTimeOffset(2026, 11, 05, 9, 0, 0, TimeSpan.FromHours(-3)), Origem.Web);

    [Fact]
    public void Cancelar_ComMotivo_FicaCanceladoEGuardaMotivoSemEspacos()
    {
        var agendamento = NovoAgendamento();

        agendamento.Cancelar("  Barbeiro doente  ");

        Assert.Equal(StatusAgendamento.Cancelado, agendamento.Status);
        Assert.Equal("Barbeiro doente", agendamento.MotivoCancelamento);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Cancelar_SemMotivo_LancaExcecaoENaoCancela(string? motivo)
    {
        var agendamento = NovoAgendamento();

        Assert.Throws<DomainException>(() => agendamento.Cancelar(motivo!));
        Assert.Equal(StatusAgendamento.Confirmado, agendamento.Status);
        Assert.Null(agendamento.MotivoCancelamento);
    }

    [Fact]
    public void Cancelar_MotivoLongoDemais_LancaExcecao()
    {
        var agendamento = NovoAgendamento();
        var motivo = new string('a', Agendamento.MotivoMaxLength + 1);

        Assert.Throws<DomainException>(() => agendamento.Cancelar(motivo));
        Assert.Equal(StatusAgendamento.Confirmado, agendamento.Status);
    }

    [Fact]
    public void Cancelar_ComMotivo_JaCancelado_LancaExcecaoEMantemMotivoAntigo()
    {
        var agendamento = NovoAgendamento();
        agendamento.Cancelar("Cliente pediu");

        Assert.Throws<DomainException>(() => agendamento.Cancelar("Outro motivo"));
        Assert.Equal("Cliente pediu", agendamento.MotivoCancelamento);
    }
}
