using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Oficina.Adapters.Data;
using Oficina.Adapters.Data.Repositories;
using Oficina.Adapters.Storage;
using Oficina.Adapters.Web.Controllers;
using Oficina.Adapters.Web.Infrastructure;
using Oficina.Adapters.Web.Security;
using Oficina.Application.Services;
using Oficina.Domain.Ports;

// Cria o builder: carrega a configuração (appsettings, variáveis de ambiente e user-secrets) e o contêiner de DI.
var builder = WebApplication.CreateBuilder(args);
var configuracao = builder.Configuration;

// Falha na partida quando faltar segredo obrigatório.
var connectionString = configuracao.GetConnectionString("Oficina");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Configure ConnectionStrings:Oficina (user-secrets ou variável ConnectionStrings__Oficina). Veja backend/README.md.");

// Lê a seção Jwt e valida o tamanho mínimo da chave antes de subir a aplicação.
var jwt = configuracao.GetSection("Jwt").Get<OpcoesJwt>() ?? new OpcoesJwt();
if (Encoding.UTF8.GetByteCount(jwt.Chave) < OpcoesJwt.TamanhoMinimoChave)
    throw new InvalidOperationException(
        $"Configure Jwt:Chave com no mínimo {OpcoesJwt.TamanhoMinimoChave} bytes (user-secrets ou variável Jwt__Chave). Veja backend/README.md.");

// Limite global de corpo. Endpoints de upload precisarão de um limite próprio.
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 256 * 1024);

// Registra o relógio do sistema (TimeProvider), usado por tokens e regras que dependem do tempo.
var servicos = builder.Services;
servicos.Configure<OpcoesJwt>(configuracao.GetSection("Jwt"));
servicos.AddSingleton(TimeProvider.System);

// Banco PostgreSQL via EF Core, unidade de trabalho e repositórios, todos com escopo por requisição.
servicos.AddDbContext<OficinaDbContext>(o => o.UseNpgsql(connectionString));
servicos.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
servicos.AddScoped<IClienteRepository, ClienteRepository>();
servicos.AddScoped<IVeiculoRepository, VeiculoRepository>();
servicos.AddScoped<IOrdemServicoRepository, OrdemServicoRepository>();
servicos.AddScoped<IUsuarioRepository, UsuarioRepository>();
servicos.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
// Serviços singleton: hash de senha, emissão de tokens e armazenamento de fotos em disco.
servicos.AddSingleton<IHashSenha, HashSenha>();
servicos.AddSingleton<IServicoDeTokens, ServicoDeTokens>();
servicos.AddSingleton<IArmazenamentoFotos>(_ => new ArmazenamentoFotosLocal(
    Path.Combine(builder.Environment.ContentRootPath, configuracao["Armazenamento:Diretorio"] ?? "App_Data/fotos")));

// Serviços de aplicação, com escopo por requisição.
servicos.AddScoped<AutenticacaoService>();
servicos.AddScoped<ClienteService>();
servicos.AddScoped<VeiculoService>();
servicos.AddScoped<OrdemServicoService>();

// Controllers com filtro global que converte exceções de domínio em ProblemDetails; enums serializados como texto.
servicos.AddControllers(o => o.Filters.Add<FiltroDeExcecoesDeDominio>())
    .AddJsonOptions(o =>
    {
        // Erros de desserialização não devem expor nomes de tipos internos.
        o.AllowInputFormatterExceptionMessages = false;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    });
// Respostas de erro no formato ProblemDetails.
servicos.AddProblemDetails();

// Autenticação JWT Bearer: valida emissor, audiência, assinatura HMAC-SHA256 e expiração.
servicos.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Emissor,
        ValidAudience = jwt.Audiencia,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Chave)),
        ValidateIssuerSigningKey = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = "name",
        RoleClaimType = "role"
    };
});
// Política padrão: exige usuário autenticado em todos os endpoints, salvo os marcados como anônimos.
servicos.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Limites de requisições por minuto para login e renovação de sessão, por IP.
var loginsPorMinuto = configuracao.GetValue("RateLimit:LoginPorMinuto", 5);
var refreshPorMinuto = configuracao.GetValue("RateLimit:RefreshPorMinuto", 30);
// Políticas de limite de taxa; respondem 429 quando o limite é excedido.
servicos.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthController.PoliticaLogin, context => PorIp(context, loginsPorMinuto));
    o.AddPolicy(AuthController.PoliticaRefresh, context => PorIp(context, refreshPorMinuto));

    static RateLimitPartition<string> PorIp(HttpContext context, int porMinuto) => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = porMinuto, Window = TimeSpan.FromMinutes(1) });
});

// Health check do banco de dados, exposto em /health.
servicos.AddHealthChecks().AddDbContextCheck<OficinaDbContext>();

// Documentação OpenAPI (Swagger), disponível para os controllers.
servicos.AddEndpointsApiExplorer();
servicos.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Oficina OS", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe o accessToken obtido em /api/auth/login."
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
    });
});

// Constrói a aplicação e monta o pipeline HTTP.
var app = builder.Build();

// Tratamento de exceções e páginas de status; erros não tratados viram 500 sem detalhes.
app.UseExceptionHandler();
app.UseStatusCodePages();

// Swagger UI somente em desenvolvimento.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Ordem do pipeline: roteamento, limite de taxa, autenticação e autorização.
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Mapeia os controllers e o endpoint de saúde, que é anônimo.
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

// Em desenvolvimento, aplica as migrations pendentes antes de atender requisições.
if (app.Environment.IsDevelopment())
{
    await using var escopo = app.Services.CreateAsyncScope();
    await escopo.ServiceProvider.GetRequiredService<OficinaDbContext>().Database.MigrateAsync();
}

// Cria o usuário inicial configurado, se ainda não existir.
await UsuarioInicial.SemearAsync(app.Services, app.Configuration);

// Inicia o servidor e aguarda o encerramento da aplicação.
await app.RunAsync();

/// <summary>Exposta para os testes de integração.</summary>
public partial class Program;
