using Agenda.Domain.Enum;
using Agenda.Domain.Exceptions;

namespace Agenda.Domain.Tests;

public class ProfissionalTests
{
    [Fact]
    public void Criar_NomeValido_NasceAtivoComId()
    {
        var profissional = Profissional.Criar("  Barbeiro 1 ", "barbeiro1", "senha-falsa");

        Assert.Equal("Barbeiro 1", profissional.Nome);
        Assert.True(profissional.Ativo);
        Assert.NotEqual(Guid.Empty, profissional.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Criar_SemNome_LancaExcecao(string? nome)
    {
        Assert.Throws<DomainException>(() => Profissional.Criar(nome!, "barbeiro1", "senha-falsa"));
    }
    [Fact]
    public void Criar_SemPassarPapel_NasceComoBarbeiro()
    {
        var profissional = Profissional.Criar("  Barbeiro 1 ", "barbeiro1", "senha-falsa");
        Assert.Equal(PapelUser.Barbeiro, profissional.Papel);
    
    }

    [Fact]
    public void Criar_PassandoPapel_NasceComoProprietario()
    {
        var profissional = Profissional.Criar("  Barbeiro 1 ", "barbeiro1", "senha-falsa", PapelUser.Proprietario);
        Assert.Equal(PapelUser.Proprietario, profissional.Papel);
    }

    [Fact]
    public void Desativar_Proprietario_LancaDomainException()
    {
        var profissional = Profissional.Criar("  Barbeiro 1 ", "barbeiro1", "senha-falsa", PapelUser.Proprietario);
        Assert.Throws<DomainException>(() => profissional.Desativar());
        Assert.True(profissional.Ativo);
    
    }

    [Fact]
    public void Desativar_BarbeiroComum_ResultadoEsperado()
    {
        var profissional = Profissional.Criar("  Barbeiro 1 ", "barbeiro1", "senha-falsa");
        profissional.Desativar();
        Assert.False(profissional.Ativo);
    
    }
}
