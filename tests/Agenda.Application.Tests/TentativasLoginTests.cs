using Microsoft.Extensions.Time.Testing;

namespace Agenda.Application.Tests;

public class TentativasLoginTests
{
    private const string Ip = "200.1.2.3";

    private static void Falhar(TentativasLogin tentativas, int vezes)
    {
        for (var i = 0; i < vezes; i++) tentativas.RegistrarFalha(Ip);
    }

    [Fact]
    public void QuatroFalhas_AindaNaoBloqueia()
    {
        var tentativas = new TentativasLogin(new FakeTimeProvider());
        Falhar(tentativas, 4);

        Assert.False(tentativas.EstaBloqueado(Ip));
    }

    [Fact]
    public void CincoFalhas_Bloqueia()
    {
        var tentativas = new TentativasLogin(new FakeTimeProvider());
        Falhar(tentativas, 5);

        Assert.True(tentativas.EstaBloqueado(Ip));
    }

    [Fact]
    public void Bloqueado_ContinuaBloqueadoDepoisDeUmMinuto()
    {
        // O bug do limitador antigo: a janela de 1 minuto virava e a senha certa passava.
        var relogio = new FakeTimeProvider();
        var tentativas = new TentativasLogin(relogio);
        Falhar(tentativas, 5);

        relogio.Advance(TimeSpan.FromMinutes(1));

        Assert.True(tentativas.EstaBloqueado(Ip));
    }

    [Fact]
    public void Bloqueado_LiberaDepoisDoTempoDeBloqueio()
    {
        var relogio = new FakeTimeProvider();
        var tentativas = new TentativasLogin(relogio);
        Falhar(tentativas, 5);

        relogio.Advance(TentativasLogin.TempoBloqueio);

        Assert.False(tentativas.EstaBloqueado(Ip));
    }

    [Fact]
    public void Sucesso_ZeraAsFalhas()
    {
        var tentativas = new TentativasLogin(new FakeTimeProvider());
        Falhar(tentativas, 4);
        tentativas.RegistrarSucesso(Ip);
        Falhar(tentativas, 1);

        Assert.False(tentativas.EstaBloqueado(Ip));
    }

    [Fact]
    public void Bloqueio_EhPorIp()
    {
        var tentativas = new TentativasLogin(new FakeTimeProvider());
        Falhar(tentativas, 5);

        Assert.False(tentativas.EstaBloqueado("200.9.9.9"));
    }
}
