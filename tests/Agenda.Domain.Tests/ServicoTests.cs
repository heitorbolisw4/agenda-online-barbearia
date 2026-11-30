using Agenda.Domain.Exceptions;

namespace Agenda.Domain.Tests;

public class ServicoTests
{
    

    [Fact]
    public void Criar_DadosValidos_NasceAtivoComId()
    {
        var nome = "Corte";
        var duracaoMin = 30;

        var servico = Servico.Criar(nome, duracaoMin);

        Assert.Equal("Corte", servico.Nome);
        Assert.Equal(30, servico.DuracaoMin);

        Assert.True(servico.Ativo);
        Assert.NotEqual(Guid.Empty, servico.Id);
        

    }



    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Criar_ServicoSemNome_LancaExcecao(string? nome)
    {
        Assert.Throws<DomainException>(() => Servico.Criar(nome!, 30));
        
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Criar_ServicoSemDuracao_LancaExcecao(int duracao)
    {
        Assert.Throws<DomainException>(() => Servico.Criar("Jose", duracao));
    }

    [Fact]
    public void Editar_DadosValidos_TrocaNomeEDuracao()
    {
        var servicoNome = "CortePromo";
        var duracaoPromo = 25;
        var servico =  Servico.Criar("CorteNormal", 30);

        servico.Editar(servicoNome, duracaoPromo);

        Assert.Equal("CortePromo", servico.Nome);
        Assert.Equal(25, servico.DuracaoMin);

    }

    [Fact]
    public void Editar_DuracaoZero_LancaDomainException()
    {
        
        var servico =  Servico.Criar("CorteNormal", 30);

        Assert.Throws<DomainException>(() => servico.Editar("servicoNome", 0));
        Assert.Equal("CorteNormal", servico.Nome);
    
    }

    [Fact]
    public void Desativar_DepoisAtivar_VoltaAFicarAtivo()
    {
        var servico =  Servico.Criar("CorteNormal", 30);
        servico.Desativar();
        Assert.False(servico.Ativo);
        servico.Ativar();
        Assert.True(servico.Ativo);
    
    
    }

}