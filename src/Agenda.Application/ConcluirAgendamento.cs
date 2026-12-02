using Agenda.Application.Exceptions;
using Agenda.Application.Interface;
using Agenda.Domain;

namespace Agenda.Application;


public class ConcluirAgendamento(IAgendamentoEscrita escrita)
{
    public async Task<Agendamento> Executar(Guid agendamentoId, Guid profissionalId)
    {
        var agendamento = await escrita.ObterPorId(agendamentoId);
        if(agendamento is null || agendamento.ProfissionalId != profissionalId)
        {
            throw new NotFoundException("Agendamento nao encontrado");
            
        }

        agendamento.Concluir();
        await escrita.Salvar();
        return agendamento;
    }
}