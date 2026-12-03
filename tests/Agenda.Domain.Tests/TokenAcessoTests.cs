using Agenda.Domain;
using Agenda.Domain.Enum;
using Agenda.Domain.Exceptions;

namespace Agenda.Domain.Tests;

public class TokenAcessoTests
{
    private static readonly DateTimeOffset Inicio = new(2026, 11, 12, 9, 0, 0, TimeSpan.FromHours(-3));

    private static Agendamento NovoAgendamento()
        => Agendamento.Criar(Guid.CreateVersion7(), Guid.CreateVersion7(), "Corte", 30, "Joao", "34999990000", Inicio, Origem.Web);

    [Fact]
    public void GerarToken_GravaSoOHashNaReserva()
    {
        var agendamento = NovoAgendamento();

        var token = agendamento.GerarTokenAcesso();

        Assert.NotEqual(token, agendamento.TokenHash);
        Assert.Equal(Agendamento.HashDoToken(token), agendamento.TokenHash);
    }

    [Fact]
    public void GerarToken_LongoESeguroParaURL()
    {
        var token = NovoAgendamento().GerarTokenAcesso();

        // 32 bytes em base64url = 43 caracteres, só [A-Za-z0-9_-].
        Assert.Equal(43, token.Length);
        Assert.Matches("^[A-Za-z0-9_-]+$", token);
    }

    [Fact]
    public void GerarToken_CadaReservaTemUmDiferente()
    {
        var tokens = Enumerable.Range(0, 1000).Select(_ => NovoAgendamento().GerarTokenAcesso()).ToHashSet();

        Assert.Equal(1000, tokens.Count);
    }

    [Fact]
    public void ReservaNova_SemToken_TemHashNulo()
    {
        Assert.Null(NovoAgendamento().TokenHash);
    }

    [Fact]
    public void CancelarPeloCliente_AntesDoHorario_UsaMotivoFixo()
    {
        var agendamento = NovoAgendamento();

        agendamento.CancelarPeloCliente(Inicio.AddHours(-1));

        Assert.Equal(StatusAgendamento.Cancelado, agendamento.Status);
        Assert.Equal(Agendamento.MotivoCanceladoPeloCliente, agendamento.MotivoCancelamento);
    }

    [Fact]
    public void CancelarPeloCliente_NoHorarioOuDepois_LancaDomainException()
    {
        var agendamento = NovoAgendamento();

        Assert.Throws<DomainException>(() => agendamento.CancelarPeloCliente(Inicio));
        Assert.Equal(StatusAgendamento.Confirmado, agendamento.Status);
    }

    [Fact]
    public void CancelarPeloCliente_JaCancelado_LancaDomainException()
    {
        var agendamento = NovoAgendamento();
        agendamento.Cancelar("Barbeiro doente");

        Assert.Throws<DomainException>(() => agendamento.CancelarPeloCliente(Inicio.AddHours(-1)));
        Assert.Equal("Barbeiro doente", agendamento.MotivoCancelamento);
    }
}
