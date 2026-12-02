using Agenda.Application.Exceptions;
using Agenda.Application.Interface;
using Agenda.Domain;

namespace Agenda.Application;

public class CancelarAgendamento(IAgendamentoEscrita escrita)
{
    public async Task<Agendamento> Executar(Guid agendamentoId, Guid profissionalId, string motivo)
    {
        var agendamento = await escrita.ObterPorId(agendamentoId);
        if(agendamento is null || agendamento.ProfissionalId != profissionalId)
        {
            throw new NotFoundException("Agendamento nao encontrado");
            
        }


        // As regras (só cancela se estiver Confirmado, motivo obrigatório) moram no Domain.
        agendamento.Cancelar(motivo);

        await escrita.Salvar();
        return agendamento;
    }
}
