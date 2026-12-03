using System.Net;
using System.Net.Http.Json;

namespace Agenda.Integration.Tests;

// Estar logado não basta: um profissional não mexe na reserva de outro.
// Aqui o "outro" é o dono, que passa em qualquer rota protegida, mas a reserva é do barbeiro.
[Collection("Api")]
public class AcessoEntreProfissionaisTests(ApiFactory api)
{
    private record ServicoCriado(Guid Id);
    private record Horario(DateTimeOffset Inicio);
    private record ReservaCriada(Guid Id, string Token);

    // Cria um serviço e uma reserva pública no primeiro horário livre do barbeiro.
    private async Task<ReservaCriada> ReservaDoBarbeiro()
    {
        var dono = api.ClienteCom(api.TokenDono);
        var servico = await (await dono.PostAsJsonAsync("/gestao/servicos",
            new { Nome = "Corte TESTE", DuracaoMin = 30 })).Content.ReadFromJsonAsync<ServicoCriado>();

        var anonimo = api.CreateClient();
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        for (var dias = 1; dias <= 7; dias++)
        {
            var data = hoje.AddDays(dias).ToString("yyyy-MM-dd");
            var livres = await anonimo.GetFromJsonAsync<List<Horario>>(
                $"/disponibilidade?profissionalId={api.BarbeiroId}&servicoId={servico!.Id}&data={data}");
            if (livres is not { Count: > 0 })
            {
                continue; // domingo não tem expediente
            }

            var resposta = await anonimo.PostAsJsonAsync("/agendamentos", new
            {
                ProfissionalId = api.BarbeiroId,
                ServicoId = servico.Id,
                livres[0].Inicio,
                ClienteNome = "Teste QA",
                ClienteTelefone = "34999998888",
            });
            Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
            return (await resposta.Content.ReadFromJsonAsync<ReservaCriada>())!;
        }

        throw new InvalidOperationException("Nenhum horário livre na próxima semana.");
    }

    [Fact]
    public async Task Outro_profissional_nao_cancela_nem_conclui_reserva_alheia()
    {
        var reserva = await ReservaDoBarbeiro();
        var dono = api.ClienteCom(api.TokenDono);

        var cancelar = await dono.PostAsJsonAsync($"/agendamentos/{reserva.Id}/cancelar", new { Motivo = "Teste" });
        var concluir = await dono.PostAsync($"/agendamentos/{reserva.Id}/concluir", null);

        // 404 e não 403: não confirma nem que a reserva existe.
        Assert.Equal(HttpStatusCode.NotFound, cancelar.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, concluir.StatusCode);

        // Prova de que o 404 era por ser de outro: o dono da reserva cancela normal.
        var doBarbeiro = await api.ClienteCom(api.TokenBarbeiro)
            .PostAsJsonAsync($"/agendamentos/{reserva.Id}/cancelar", new { Motivo = "Teste" });
        Assert.Equal(HttpStatusCode.OK, doBarbeiro.StatusCode);
    }

    [Fact]
    public async Task Link_privado_so_abre_com_o_token_certo()
    {
        var reserva = await ReservaDoBarbeiro();
        var anonimo = api.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync($"/reservas/{reserva.Token}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync($"/reservas/{reserva.Token}x")).StatusCode);
    }
}
