using Agenda.Domain.Enum;
using Agenda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Agenda.Integration.Tests;

// O que roda quando a API sobe em produção: migra o banco e cria o primeiro proprietário.
public class InicializacaoBancoTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private AgendaDbContext NovoContexto() =>
        new(new DbContextOptionsBuilder<AgendaDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options);

    private static readonly ProprietarioInicial Dono = new("Dono Teste", "dono", "senha-forte-123");

    [Fact]
    public async Task Banco_vazio_migra_e_cria_o_proprietario_com_expediente()
    {
        await using var db = NovoContexto();

        var criou = await InicializacaoBanco.Executar(db, Dono);

        Assert.True(criou);
        var dono = await db.Profissionais.SingleAsync();
        Assert.Equal(PapelUser.Proprietario, dono.Papel);
        Assert.Equal("dono", dono.Login);
        Assert.True(BCrypt.Net.BCrypt.Verify("senha-forte-123", dono.SenhaHash));
        Assert.Equal(6, await db.Expedientes.CountAsync(e => e.ProfissionalId == dono.Id));
    }

    [Fact]
    public async Task Segunda_subida_nao_duplica_o_proprietario()
    {
        await using (var db = NovoContexto())
        {
            await InicializacaoBanco.Executar(db, Dono);
        }

        await using var outra = NovoContexto();
        var criou = await InicializacaoBanco.Executar(outra, Dono with { Login = "outro" });

        Assert.False(criou);
        Assert.Equal(1, await outra.Profissionais.CountAsync());
    }

    [Fact]
    public async Task Sem_configuracao_so_migra()
    {
        await using var db = NovoContexto();

        var criou = await InicializacaoBanco.Executar(db, null);

        Assert.False(criou);
        Assert.Empty(await db.Profissionais.ToListAsync());
    }

    [Fact]
    public async Task Variaveis_vazias_contam_como_sem_configuracao()
    {
        await using var db = NovoContexto();

        var criou = await InicializacaoBanco.Executar(db, new ProprietarioInicial("", "", ""));

        Assert.False(criou);
        Assert.Empty(await db.Profissionais.ToListAsync());
    }

    [Fact]
    public async Task Senha_curta_impede_a_subida()
    {
        await using var db = NovoContexto();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => InicializacaoBanco.Executar(db, Dono with { Senha = "123" }));
    }
}
