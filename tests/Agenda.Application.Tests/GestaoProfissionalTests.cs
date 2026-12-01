using Agenda.Application.Exceptions;
using Agenda.Application.Interface;
using Agenda.Domain;
using Agenda.Domain.Exceptions;

namespace Agenda.Application.Tests;



public class GestaoProfissionalTests
{
    [Fact]
    public async Task Criar_LoginRepetido_LancaConflictException()
    {
        var authFake = new AuthFake();
        var repoFake = new ProfissionalFake();
        var gestao = new GestaoProfissionais(repoFake, authFake);
        
        await gestao.Criar("Joao Oliveira", "joao1", "senha123");
        await Assert.ThrowsAsync<ConflictException>( () => gestao.Criar("Joao Silva", "joao1", "senha123"));
        Assert.Equal(1, repoFake.VezesSalvou);
    
        
    }

    [Fact]
    public async Task Criar_SenhaCurta_LancaDomainException()
    {
        var authFake = new AuthFake();
        var repoFake = new ProfissionalFake();
        var gestao = new GestaoProfissionais(repoFake, authFake);

        await Assert.ThrowsAsync<DomainException>( () => gestao.Criar("Joao Silva", "joao1", "123"));
    

    }


    [Fact]
    public async Task Criar_DadosValidos_HashNaSenha()
    {
        var authFake = new AuthFake();
        var repoFake = new ProfissionalFake();
        var gestao = new GestaoProfissionais(repoFake, authFake);
    
        var criado = await gestao.Criar("Joao Oliveira", "joao1", "senha123");
        Assert.Equal("hash-senha123", criado.SenhaHash);
        
    }
    [Fact]
    public async Task Criar_Profissional_RetornaExpediente()
    {
        var authFake = new AuthFake();
        var repoFake = new ProfissionalFake();
        var gestao = new GestaoProfissionais(repoFake, authFake);
        var profissional = await gestao.Criar("Joao Oliveira", "joao1", "senha123");
        Assert.Equal(6, repoFake.Expedientes.Count);
        Assert.All(repoFake.Expedientes, e => Assert.Equal(profissional.Id, e.ProfissionalId));
        Assert.DoesNotContain(repoFake.Expedientes, e => e.DiaSemana == DayOfWeek.Sunday);
    }






    internal class ProfissionalFake : IProfissionalRepositorio
    {
        public int VezesSalvou = 0;
        public List<PeriodoExpediente> Expedientes { get; } = new();
        public List<Profissional> Profissionais {get;set;} = [];
        public Task<Profissional?> BuscarPorId(Guid profissionalId)
        {
            return Task.FromResult(Profissionais.FirstOrDefault(p => p.Id == profissionalId));
        }

        public void Adicionar(Profissional profissional)
        {
            
            Profissionais.Add(profissional);

        }

        public Task<List<Profissional>> ListarProfissionais()
        {
            return Task.FromResult(Profissionais);
        }

        public Task<bool> LoginExiste(string login)
        {
            return Task.FromResult(Profissionais.Any(p => p.Login == login));
        }

        public Task Salvar()
        {
            VezesSalvou += 1;
            return Task.CompletedTask;
        }

        public void AdicionarExpediente(PeriodoExpediente expediente)
        {
            Expedientes.Add(expediente);
        }
    }

    internal class AuthFake : IAuthService
    {
        private const string HashFixo = "$2b$14$abc123def456ghi789jkl012mno345pqr678stu901vwx234yz567";
        private const string SenhaFixa = "senha123";
        public bool Conferir(string senha, string hash)
        => senha == SenhaFixa && hash == HashFixo;

        public string Hash(string senha)
        => "hash-" + senha;
    }
}