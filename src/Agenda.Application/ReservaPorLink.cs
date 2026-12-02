using Agenda.Application.Exceptions;
using Agenda.Application.Interface;
using Agenda.Domain;

namespace Agenda.Application;

// O cliente abre o link privado da reserva: vê e, se quiser, cancela. Sem login.
// Quem tem o token tem acesso (capability URL), então token errado e reserva
// inexistente dão a mesma resposta: 404, sem dizer qual dos dois foi.
public class ReservaPorLink(IAgendamentoEscrita escrita, TimeProvider relogio)
{
    public Task<Agendamento> Obter(string token) => Buscar(token);

    public bool PodeCancelar(Agendamento agendamento)
        => agendamento.PodeSerCanceladoPeloCliente(relogio.GetUtcNow());

    public async Task<Agendamento> Cancelar(string token)
    {
        var agendamento = await Buscar(token);

        // Regras (só Confirmado, só antes do horário, motivo fixo) moram no Domain.
        agendamento.CancelarPeloCliente(relogio.GetUtcNow());

        await escrita.Salvar();
        return agendamento;
    }

    private async Task<Agendamento> Buscar(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new NotFoundException("Reserva nao encontrada");
        }
        return await escrita.ObterPorTokenHash(Agendamento.HashDoToken(token))
            ?? throw new NotFoundException("Reserva nao encontrada");
    }
}
