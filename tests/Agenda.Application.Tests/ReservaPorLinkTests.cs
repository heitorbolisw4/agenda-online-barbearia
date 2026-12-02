using Agenda.Application.Exceptions;
using Agenda.Domain;
using Agenda.Domain.Enum;
using Agenda.Domain.Exceptions;
using Microsoft.Extensions.Time.Testing;

namespace Agenda.Application.Tests;

public class ReservaPorLinkTests
{
    // Reserva quinta 12/11/2026 às 09:00 (SP). Relógio padrão: terça 10/11, 10:00 (SP).
    private static readonly DateTimeOffset Inicio = new(2026, 11, 12, 9, 0, 0, TimeSpan.FromHours(-3));
    private static readonly DateTimeOffset Antes = new(2026, 11, 10, 13, 0, 0, TimeSpan.Zero);

    private static async Task<(EscritaFake escrita, Agendamento agendamento, string token)> ReservaComLink()
    {
        var escrita = new EscritaFake();
        var agendamento = Agendamento.Criar(Guid.CreateVersion7(), Guid.CreateVersion7(), "Corte", 30, "Joao", "34999990000", Inicio, Origem.Web);
        var token = agendamento.GerarTokenAcesso();
        await escrita.AdicionarAgendamento(agendamento);
        return (escrita, agendamento, token);
    }

    [Fact]
    public async Task Obter_TokenCerto_DevolveAReserva()
    {
        var (escrita, agendamento, token) = await ReservaComLink();

        var achado = await new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).Obter(token);

        Assert.Same(agendamento, achado);
    }

    [Theory]
    [InlineData("token-que-nao-existe")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Obter_TokenErrado_LancaNotFound(string token)
    {
        var (escrita, _, _) = await ReservaComLink();

        await Assert.ThrowsAsync<NotFoundException>(() => new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).Obter(token));
    }

    [Fact]
    public async Task Obter_PeloId_NaoAcha()
    {
        // O Id não serve de chave: só o token abre a reserva.
        var (escrita, agendamento, _) = await ReservaComLink();

        await Assert.ThrowsAsync<NotFoundException>(() => new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).Obter(agendamento.Id.ToString()));
    }

    [Fact]
    public async Task Cancelar_AntesDoHorario_CancelaComMotivoDoClienteESalva()
    {
        var (escrita, agendamento, token) = await ReservaComLink();

        await new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).Cancelar(token);

        Assert.Equal(StatusAgendamento.Cancelado, agendamento.Status);
        Assert.Equal(Agendamento.MotivoCanceladoPeloCliente, agendamento.MotivoCancelamento);
        Assert.Equal(1, escrita.Salvamentos);
    }

    [Fact]
    public async Task Cancelar_DepoisQueComecou_LancaDomainExceptionENaoSalva()
    {
        var (escrita, agendamento, token) = await ReservaComLink();
        var sut = new ReservaPorLink(escrita, new FakeTimeProvider(Inicio.AddMinutes(1)));

        await Assert.ThrowsAsync<DomainException>(() => sut.Cancelar(token));
        Assert.Equal(StatusAgendamento.Confirmado, agendamento.Status);
        Assert.Equal(0, escrita.Salvamentos);
    }

    [Fact]
    public async Task Cancelar_DuasVezes_LancaDomainException()
    {
        var (escrita, _, token) = await ReservaComLink();
        var sut = new ReservaPorLink(escrita, new FakeTimeProvider(Antes));
        await sut.Cancelar(token);

        await Assert.ThrowsAsync<DomainException>(() => sut.Cancelar(token));
        Assert.Equal(1, escrita.Salvamentos);
    }

    [Fact]
    public async Task Cancelar_TokenErrado_LancaNotFoundENaoSalva()
    {
        var (escrita, agendamento, _) = await ReservaComLink();

        await Assert.ThrowsAsync<NotFoundException>(() => new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).Cancelar("outro-token"));
        Assert.Equal(StatusAgendamento.Confirmado, agendamento.Status);
        Assert.Equal(0, escrita.Salvamentos);
    }

    [Fact]
    public async Task PodeCancelar_SoAntesDoHorarioESeConfirmado()
    {
        var (escrita, agendamento, token) = await ReservaComLink();

        Assert.True(new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).PodeCancelar(agendamento));
        Assert.False(new ReservaPorLink(escrita, new FakeTimeProvider(Inicio)).PodeCancelar(agendamento));

        await new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).Cancelar(token);
        Assert.False(new ReservaPorLink(escrita, new FakeTimeProvider(Antes)).PodeCancelar(agendamento));
    }
}
