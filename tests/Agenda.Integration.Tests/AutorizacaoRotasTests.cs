using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Agenda.Integration.Tests;

// Todas as classes da coleção "Api" usam a MESMA ApiFactory:
// um container, um banco e um login de cada papel para a suíte inteira.
[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;

// Quem pode chamar cada rota da API.
// - Pública: qualquer um, sem token.
// - Logado: precisa de token (barbeiro ou dono). Sem token = 401.
// - Dono: só papel Proprietario. Sem token = 401, barbeiro = 403.
[Collection("Api")]
public class AutorizacaoRotasTests(ApiFactory api)
{
    private static readonly string IdQualquer = Guid.NewGuid().ToString();

    public static TheoryData<string, string> RotasDeLogado => new()
    {
        { "POST", $"/agendamentos/{IdQualquer}/cancelar" },
        { "POST", $"/agendamentos/{IdQualquer}/concluir" },
        { "GET", "/minha-agenda?data=2026-12-03" },
        { "POST", "/minha-agenda/reservas" },
    };

    public static TheoryData<string, string> RotasDoDono => new()
    {
        { "GET", "/gestao/servicos" },
        { "POST", "/gestao/servicos" },
        { "PUT", $"/gestao/servicos/{IdQualquer}" },
        { "POST", $"/gestao/servicos/{IdQualquer}/ativar" },
        { "POST", $"/gestao/servicos/{IdQualquer}/desativar" },
        { "GET", "/gestao/profissionais" },
        { "POST", "/gestao/profissionais" },
        { "POST", $"/gestao/profissionais/{IdQualquer}/ativar" },
        { "POST", $"/gestao/profissionais/{IdQualquer}/desativar" },
    };

    // /login fica de fora daqui: tem teste próprio (com senha errada ele responde 401 por outro motivo).
    public static TheoryData<string, string> RotasPublicas => new()
    {
        { "GET", "/servicos" },
        { "GET", "/profissionais" },
        { "GET", $"/disponibilidade?profissionalId={IdQualquer}&servicoId={IdQualquer}&data=2026-12-03" },
        { "POST", "/agendamentos" },
        { "GET", "/reservas/token-que-nao-existe" },
        { "POST", "/reservas/token-que-nao-existe/cancelar" },
    };

    // Lista oficial de rotas. Rota nova sem classificação aqui faz o teste de cobertura falhar.
    private static readonly string[] RotasClassificadas =
    [
        "POST /login",
        "GET /servicos",
        "GET /profissionais",
        "GET /disponibilidade",
        "POST /agendamentos",
        "GET /reservas/{token}",
        "POST /reservas/{token}/cancelar",
        "POST /agendamentos/{id:guid}/cancelar",
        "POST /agendamentos/{id:guid}/concluir",
        "GET /minha-agenda",
        "POST /minha-agenda/reservas",
        "GET /gestao/servicos",
        "POST /gestao/servicos",
        "PUT /gestao/servicos/{id:Guid}",
        "POST /gestao/servicos/{id:Guid}/ativar",
        "POST /gestao/servicos/{id:Guid}/desativar",
        "GET /gestao/profissionais/",
        "POST /gestao/profissionais/",
        "POST /gestao/profissionais/{id:Guid}/ativar",
        "POST /gestao/profissionais/{id:Guid}/desativar",
    ];

    // Corpo com todos os campos que alguma rota lê. Campos sobrando são ignorados pelo .NET.
    // Nome e login vazios: se a rota de gestão deixar passar, ela recusa (422) e não cria nada.
    private static HttpRequestMessage Requisicao(string metodo, string url)
    {
        var req = new HttpRequestMessage(new HttpMethod(metodo), url);
        if (metodo != "GET")
        {
            req.Content = JsonContent.Create(new
            {
                Motivo = "Teste de autorização",
                ProfissionalId = Guid.NewGuid(),
                ServicoId = Guid.NewGuid(),
                Inicio = DateTimeOffset.UtcNow.AddDays(1),
                ClienteNome = "Teste QA",
                ClienteTelefone = "34999998888",
                Nome = "",
                DuracaoMin = 0,
                Login = "",
                Senha = "",
            });
        }
        return req;
    }

    private static void PassouDaAutorizacao(HttpStatusCode status, string metodo, string url)
    {
        // 404/400/422 aqui é normal (id inventado, corpo vazio): o que importa é não ser barrado na porta.
        Assert.True(status is not HttpStatusCode.Unauthorized and not HttpStatusCode.Forbidden,
            $"{metodo} {url} deveria passar da autorização, mas respondeu {(int)status}.");
    }

    // ---------- Anônimo ----------

    [Theory]
    [MemberData(nameof(RotasDeLogado))]
    [MemberData(nameof(RotasDoDono))]
    public async Task Anonimo_em_rota_protegida_recebe_401(string metodo, string url)
    {
        var resposta = await api.CreateClient().SendAsync(Requisicao(metodo, url));

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Theory]
    [MemberData(nameof(RotasPublicas))]
    public async Task Anonimo_em_rota_publica_passa(string metodo, string url)
    {
        var resposta = await api.CreateClient().SendAsync(Requisicao(metodo, url));

        PassouDaAutorizacao(resposta.StatusCode, metodo, url);
    }

    [Fact]
    public async Task Login_e_publico()
    {
        var resposta = await api.CreateClient().PostAsJsonAsync("/login",
            new { Login = ApiFactory.LoginBarbeiro, Senha = api.SenhaBarbeiro });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Catalogo_publico_responde_200_sem_token()
    {
        var anonimo = api.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync("/servicos")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync("/profissionais")).StatusCode);
    }

    // ---------- Barbeiro ----------

    [Theory]
    [MemberData(nameof(RotasDoDono))]
    public async Task Barbeiro_em_rota_do_dono_recebe_403(string metodo, string url)
    {
        var resposta = await api.ClienteCom(api.TokenBarbeiro).SendAsync(Requisicao(metodo, url));

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Theory]
    [MemberData(nameof(RotasDeLogado))]
    public async Task Barbeiro_em_rota_de_logado_passa(string metodo, string url)
    {
        var resposta = await api.ClienteCom(api.TokenBarbeiro).SendAsync(Requisicao(metodo, url));

        PassouDaAutorizacao(resposta.StatusCode, metodo, url);
    }

    [Fact]
    public async Task Barbeiro_ve_a_propria_agenda()
    {
        var resposta = await api.ClienteCom(api.TokenBarbeiro).GetAsync("/minha-agenda?data=2026-12-03");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // ---------- Dono ----------

    [Theory]
    [MemberData(nameof(RotasDoDono))]
    [MemberData(nameof(RotasDeLogado))]
    public async Task Dono_passa_em_rota_protegida(string metodo, string url)
    {
        var resposta = await api.ClienteCom(api.TokenDono).SendAsync(Requisicao(metodo, url));

        PassouDaAutorizacao(resposta.StatusCode, metodo, url);
    }

    [Fact]
    public async Task Dono_lista_servicos_e_profissionais_da_gestao()
    {
        var dono = api.ClienteCom(api.TokenDono);

        Assert.Equal(HttpStatusCode.OK, (await dono.GetAsync("/gestao/servicos")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await dono.GetAsync("/gestao/profissionais")).StatusCode);
    }

    // ---------- Token adulterado ----------

    [Fact]
    public async Task Token_assinado_com_outra_chave_recebe_401()
    {
        // Alguém monta um token "Proprietario" na mão, sem saber a chave do servidor.
        var falso = GerarToken(chave: Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
            papel: "Proprietario", expira: DateTime.UtcNow.AddHours(1));

        var resposta = await api.ClienteCom(falso).GetAsync("/gestao/servicos");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Token_vencido_recebe_401()
    {
        // Chave certa, mas venceu há 1 hora (a tolerância padrão do .NET é 5 minutos).
        var vencido = GerarToken(chave: api.ChaveJwt, papel: "Proprietario", expira: DateTime.UtcNow.AddHours(-1));

        var resposta = await api.ClienteCom(vencido).GetAsync("/gestao/servicos");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Cabecalho_sem_Bearer_recebe_401()
    {
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", api.TokenDono);

        var resposta = await cliente.GetAsync("/gestao/servicos");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    // ---------- Cobertura ----------

    [Fact]
    public void Toda_rota_da_API_esta_classificada_neste_arquivo()
    {
        // Lê as rotas que o Program.cs registrou de verdade.
        var rotas = api.Services.GetServices<EndpointDataSource>()
            .SelectMany(fonte => fonte.Endpoints)
            .OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()?.HttpMethods ?? ["?"])
                .Select(m => $"{m} {e.RoutePattern.RawText}"))
            .ToHashSet();

        var semClassificacao = rotas.Except(RotasClassificadas).ToList();
        var sumiram = RotasClassificadas.Except(rotas).ToList();

        Assert.True(semClassificacao.Count == 0,
            "Rota nova sem teste de autorização: " + string.Join(", ", semClassificacao)
            + ". Classifique em RotasPublicas, RotasDeLogado ou RotasDoDono.");
        Assert.True(sumiram.Count == 0, "Rota listada que não existe mais: " + string.Join(", ", sumiram));
    }

    private static string GerarToken(string chave, string papel, DateTime expira)
    {
        var credenciais = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "BarbeariaApi",
            audience: "BarbeariaProfissionais",
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, papel),
            ],
            notBefore: expira.AddHours(-2),
            expires: expira,
            signingCredentials: credenciais);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
