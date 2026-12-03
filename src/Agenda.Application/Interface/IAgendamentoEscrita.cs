using Agenda.Domain;

namespace Agenda.Application.Interface;



public interface IAgendamentoEscrita
{
    Task AdicionarAgendamento(Agendamento agendamento);
    Task<Agendamento?> ObterPorId(Guid id);
    // Busca pelo hash do token do link privado (o token puro nunca chega ao banco).
    Task<Agendamento?> ObterPorTokenHash(string tokenHash);
    Task Salvar();
}
