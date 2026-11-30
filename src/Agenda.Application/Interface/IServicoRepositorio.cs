using Agenda.Domain;

namespace Agenda.Application.Interface;


public interface IServicoRepositorio
{
    Task<List<Servico>> ListarServicos();
    void AdicionarNovoServico(Servico servico);
    Task<Servico?> BuscarPorId(Guid servicoId);
    Task Salvar();
}