using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Agenda.Integration.Tests;

// Sobe a API inteira (Program.cs de verdade) em memória, ligada a um PostgreSQL num container.
// O HttpClient criado aqui fala com a API sem abrir porta de rede.
// Senha e chave do JWT são sorteadas a cada execução: nada de segredo no repositório.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public string ChaveJwt { get; } = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

    public const string LoginDono = "dono";
    public string SenhaDono { get; } = Guid.NewGuid().ToString("N");

    public const string LoginBarbeiro = "barbeiro";
    public string SenhaBarbeiro { get; } = Guid.NewGuid().ToString("N");

    // Preenchidos no InitializeAsync, depois de logar de verdade pelo /login.
    public string TokenDono { get; private set; } = "";
    public string TokenBarbeiro { get; private set; } = "";
    public Guid BarbeiroId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" e não "Development": não roda o seed de exemplo nem exige Seed:SenhaDev.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Agenda", _postgres.GetConnectionString());
        builder.UseSetting("JwtSettings:Key", ChaveJwt);
        // O Program.cs cria o primeiro proprietário a partir daqui, igual em produção.
        builder.UseSetting("ProprietarioInicial:Nome", "Dono Teste");
        builder.UseSetting("ProprietarioInicial:Login", LoginDono);
        builder.UseSetting("ProprietarioInicial:Senha", SenhaDono);
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Primeira chamada a CreateClient sobe a API (migra o banco e cria o dono).
        var anonimo = CreateClient();
        TokenDono = await Logar(anonimo, LoginDono, SenhaDono);

        // O barbeiro nasce pela própria rota de gestão, como o dono faria pelo painel.
        var dono = ClienteCom(TokenDono);
        var resposta = await dono.PostAsJsonAsync("/gestao/profissionais",
            new { Nome = "Barbeiro Teste", Login = LoginBarbeiro, Senha = SenhaBarbeiro });
        resposta.EnsureSuccessStatusCode();
        BarbeiroId = (await resposta.Content.ReadFromJsonAsync<ProfissionalCriado>())!.Id;

        TokenBarbeiro = await Logar(anonimo, LoginBarbeiro, SenhaBarbeiro);
    }

    // xUnit chama este (IAsyncLifetime); o da WebApplicationFactory é explícito, por isso o "new".
    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public HttpClient ClienteCom(string token)
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private static async Task<string> Logar(HttpClient cliente, string login, string senha)
    {
        var resposta = await cliente.PostAsJsonAsync("/login", new { Login = login, Senha = senha });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<TokenResposta>())!.Token;
    }

    private record TokenResposta(string Token);
    private record ProfissionalCriado(Guid Id);
}
