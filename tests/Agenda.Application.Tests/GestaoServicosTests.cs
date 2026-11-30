using Agenda.Application.Exceptions;
using Agenda.Application.Interface;
using Agenda.Domain;

namespace Agenda.Application.Tests;


public class GestaoServicosTests
{

    [Fact]
    public async Task Ativar_ServicoDesativado_FicaAtivoESalva()
    {
    
        var repo = new ServicoFake();
        var servico =  Servico.Criar("CorteFake", 30);
        servico.Desativar();


        repo.AdicionarNovoServico(servico);
        var gestao = new GestaoServicos(repo);
        await gestao.Ativar(servico.Id);
        
        Assert.True(servico.Ativo);
        Assert.Equal(1, repo.VezesSalvou);

    }
    [Fact]
    public async Task Desativar_ServicoAtivo_FicaInativoESalva()
    {
        var repo = new ServicoFake();
        var servico =  Servico.Criar("CorteFake", 30);

        
        
        repo.AdicionarNovoServico(servico);
        
        var gestao = new GestaoServicos(repo);
        
        await gestao.Desativar(servico.Id);
        Assert.False(servico.Ativo);
        Assert.Equal(1, repo.VezesSalvou);
    
    }

    [Fact]
    public async Task Editar_IdInexistente_LancaNotFound()
    {
        var repo = new ServicoFake();
        var gestao = new GestaoServicos(repo);
        await Assert.ThrowsAsync<NotFoundException>(() => gestao.Editar(Guid.NewGuid(), "X", 30));
        Assert.Equal(0, repo.VezesSalvou);

    }

    [Fact]
    public async Task Criar_Dados_Validos_AdicionaNaListaESalva()
    {
        var repo = new ServicoFake();
        var gestao = new GestaoServicos(repo);
        var criado = await gestao.Criar("CorteFake", 30);
        Assert.Single(repo.Servicos);
        Assert.Equal("CorteFake", criado.Nome);
    }






    internal class ServicoFake : IServicoRepositorio
    {
        public int VezesSalvou = 0;
        public List<Servico> Servicos {get;set;} = [];
        public void AdicionarNovoServico(Servico servico)
        {
            Servicos.Add(servico);
        }

        public Task<Servico?> BuscarPorId(Guid servicoId)
        {
            return Task.FromResult(Servicos.FirstOrDefault(s => s.Id == servicoId));
        }

        public Task<List<Servico>> ListarServicos()
        {
            return Task.FromResult(Servicos);
        }

        public Task Salvar()
        {
            VezesSalvou += 1;
            return Task.CompletedTask;
            

        }
    }
}