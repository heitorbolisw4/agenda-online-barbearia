using Agenda.Domain;

namespace Agenda.Application.Interface;


public interface IProfissionalRepositorio
{
    Task<List<Profissional>> ListarProfissionais();
    void Adicionar(Profissional profissional);
    Task<Profissional?> BuscarPorId(Guid profissionalId);
    Task Salvar();
    Task<bool> LoginExiste(string login);
    void AdicionarExpediente(PeriodoExpediente expediente);
}