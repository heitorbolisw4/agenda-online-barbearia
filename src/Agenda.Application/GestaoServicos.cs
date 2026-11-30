using Agenda.Application.Exceptions;
using Agenda.Application.Interface;
using Agenda.Domain;

namespace Agenda.Application;


public class GestaoServicos(IServicoRepositorio servicoRepositorio)
{

    public async Task<Servico> Criar(string nome, int duracaoMin)
    {
        var servico = Servico.Criar(nome, duracaoMin);
        servicoRepositorio.AdicionarNovoServico(servico);
        await servicoRepositorio.Salvar();
        return servico;
    }
    public async Task<Servico> Editar(Guid servicoId, string novoNome, int novaDuracaoMin)
    {
        var servico = await BuscarOuFalhar(servicoId);
        servico.Editar(novoNome, novaDuracaoMin);

        await servicoRepositorio.Salvar();
        return servico;
    }
    public async Task<Servico> Ativar(Guid servicoId)
    {
        var servico = await BuscarOuFalhar(servicoId);
        servico.Ativar();
        await servicoRepositorio.Salvar();
        return servico;
    }
    public async Task<Servico> Desativar(Guid servicoId)
    {
        var servico = await BuscarOuFalhar(servicoId);
        servico.Desativar();
        await servicoRepositorio.Salvar();
        return servico;
        
    }
    private async Task<Servico> BuscarOuFalhar(Guid servicoId)
    {
        var res = await servicoRepositorio.BuscarPorId(servicoId) ?? throw new NotFoundException("Serviço não Localizado");

        return res;
    }

}