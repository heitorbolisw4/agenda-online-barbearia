using System.Text;
using Agenda.Application;
using Agenda.Application.Interface;
using Agenda.Infrastructure.Persistence;
using Agenda.Infrastructure.Security;
using Agenda.Web.Endpoints;
using Agenda.Web.Exceptions;
using Agenda.Web.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Sem connection string a API até sobe, mas falha na primeira requisição. Melhor falhar já no start.
var conn = builder.Configuration.GetConnectionString("Agenda")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Agenda (dev: user-secrets; produção: variável ConnectionStrings__Agenda).");
builder.Services.AddDbContext<AgendaDbContext>( options => options.UseNpgsql( conn ) );
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.AddScoped<IDisponibilidadeLeitura, DisponibilidadeLeitura>();
builder.Services.AddScoped<ConsultarHorariosLivres>();
builder.Services.AddScoped<IAgendamentoEscrita, AgendamentoEscrita>();
builder.Services.AddScoped<CriarAgendamento>();
builder.Services.AddScoped<CancelarAgendamento>();
builder.Services.AddScoped<ReservaPorLink>();
builder.Services.AddScoped<ConcluirAgendamento>();
builder.Services.AddScoped<ICatalogoLeitura, CatalogoLeitura>();
builder.Services.AddScoped<ListarAgendaDoDia>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IServicoRepositorio, ServicoRepositorio>();
builder.Services.AddScoped<IProfissionalRepositorio, ProfissionalRepositorio>();
builder.Services.AddScoped<GestaoServicos>();
builder.Services.AddScoped<GestaoProfissionais>();
// Singleton: a contagem de senhas erradas precisa sobreviver entre uma requisição e outra.
builder.Services.AddSingleton<TentativasLogin>();
// Issuer, Audience e Expiration ficam no appsettings.json (valem em qualquer ambiente).
// A Key é segredo: dev usa user-secrets, produção usa a variável JwtSettings__Key.
var jwt = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
    ?? throw new InvalidOperationException("Seção JwtSettings não encontrada no appsettings.json.");
// HMAC-SHA256 exige chave de pelo menos 256 bits (32 bytes). Chave curta = token fácil de forjar.
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException("JwtSettings:Key ausente ou curta (mínimo 32 bytes). Dev: user-secrets; produção: variável JwtSettings__Key.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
{
    ValidIssuer = jwt.Issuer,
    ValidAudience = jwt.Audience, 
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
});
builder.Services.AddAuthorization();

// CORS: deixa o front React (outra porta) chamar a API pelo navegador.
// Origens em "Cors:Origens"; sem config, libera o Vite padrão (localhost:5173).
var origens = builder.Configuration.GetSection("Cors:Origens").Get<string[]>() ?? ["http://localhost:5173"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origens).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddSingleton(TimeProvider.System);

// Em produção a API fica atrás do Caddy, que recebe o HTTPS e repassa em HTTP.
// Sem isso, a API acha que a requisição veio em HTTP e o UseHttpsRedirection entra em loop.
// Limpar as listas confia no cabeçalho de qualquer origem: seguro só porque a porta da API
// não é publicada no compose de produção (só o Caddy alcança a API).
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});
// /login: no máximo 5 requisições por minuto por IP (certas ou erradas). Passou disso, 429 até a janela virar.
// Janela fixa só freia rajada; quem bloqueia senha errada de verdade é o TentativasLogin.
// O IP vem do X-Forwarded-For (UseForwardedHeaders), senão todo mundo seria o IP do Caddy.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Migra o banco e cria o primeiro proprietário (se configurado e se ainda não existir).
// Produção: variáveis ProprietarioInicial__Nome, ProprietarioInicial__Login e ProprietarioInicial__Senha.
// Depois que ele existe, essas variáveis podem sair do servidor.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AgendaDbContext>();
    var proprietario = app.Configuration.GetSection("ProprietarioInicial").Get<ProprietarioInicial>();
    if (await InicializacaoBanco.Executar(db, proprietario))
    {
        app.Logger.LogInformation("Proprietário inicial '{Login}' criado.", proprietario!.Login);
    }

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();

        // Banco vazio na máquina local? Cria barbeiros, serviços e expedientes de exemplo.
        var senhaDev = app.Configuration["Seed:SenhaDev"] ?? throw new InvalidOperationException("Configure Seed:SenhaDev no user-secrets");
        await SeedDesenvolvimento.Executar(db, senhaDev);
    }
}

app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseExceptionHandler();
app.UseCors();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();


app.MapAutenticacao();
app.MapDisponibilidade();
app.MapAgendamentos();
app.MapCatalogo();
app.MapGestao();
app.MapProfissional();
app.Run();

