using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SurveillanceAPI.Applications.Authentication;
using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Infraestructure.OpenApi;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Infraestructure.Persistence;
using SurveillanceAPI.Infraestructure.Persistence.Repositories;
using SurveillanceAPI.Infrastructure.ExceptionHandling;
using SurveillanceAPI.Inteface;
using SurveillanceAPI.Interface;
using SurveillanceAPI.Interfaces;
using SurveillanceAPI.Services.Impacto;
using SurveillanceAPI.Infrastructure.Persistence.Repository;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Transcricao;
using SurveillanceAPI.Applications.Fechamento;
using Microsoft.Extensions.Options;
using SurveillanceAPI.Applications.Catalogo;
using SurveillanceAPI.Applications.Estoque;
using SurveillanceAPI.Applications.Ranking;
using SurveillanceAPI.Applications.Resumo;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Core.Email;
using SurveillanceAPI.Core.Engine;
using SurveillanceAPI.Core.Regras;

var builder = WebApplication.CreateBuilder(args);


var usarForwardedHeaders = builder.Configuration.GetValue<bool>("ForwardedHeaders:Habilitado");
if (usarForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
        o.KnownProxies.Clear();
    });
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


var jwt = builder.Configuration.GetSection(ConfiguracoesJwt.SectionName).Get<ConfiguracoesJwt>() ?? new ConfiguracoesJwt();
jwt.Validar();
builder.Services.AddSingleton(jwt);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var p = ctx.Principal!;
                var repo = ctx.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();

                var u = Guid.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                    ? await repo.ObterPorIdAsync(id, ctx.HttpContext.RequestAborted)
                    : null;

                var pendenteNoToken = p.HasClaim(GeradorTokenJwt.ClaimDeveTrocarSenha, "true");
                var emitidoEm = (ctx.SecurityToken as JsonWebToken)?.IssuedAt;

                if (u is null
                    || !u.StatusUsuario
                    || u.TipoUsuario.NomeTipoUsuario != p.FindFirstValue(ClaimTypes.Role)
                    || u.DeveTrocarSenha != pendenteNoToken
                    || SenhaAlteradaDepoisDoToken(u, emitidoEm))
                {
                    ctx.Fail("Token não é mais válido.");
                }
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddSingleton<IHashSenha, HashSenha>();
builder.Services.AddSingleton<IGeradorTokenJwt, GeradorTokenJwt>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<ILojaRepository, LojaRepository>();
builder.Services.AddEmailSender(builder.Configuration, builder.Environment);

if (!builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(builder.Configuration[$"{RedefinicaoSenhaOptions.SectionName}:UrlBase"]))
    throw new InvalidOperationException("RedefinicaoSenha:UrlBase não configurado.");

builder.Services.AddScoped<AutenticacaoService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddSingleton<ProcessadorFotoPerfil>();
builder.Services.AddScoped<LojaService>();


builder.Services.AddScoped<IConciliacaoRegra, ValorUnitarioRegra>();
builder.Services.AddScoped<IConciliacaoRegra, QuantidadeRegra>();
builder.Services.AddScoped<IConciliacaoRegra, NcmRegra>();
builder.Services.AddScoped<IConciliacaoRegra, UnidadeMedidaRegra>();
builder.Services.AddScoped<IConciliacaoRegra, CfopRegra>();
builder.Services.AddScoped<IConciliacaoRegra, CodigoProdutoRegra>();
builder.Services.AddScoped<IConciliacaoRepository, ConciliacaoRepository>();


builder.Services.AddScoped<ConciliacaoEngine>();
builder.Services.AddScoped<CalculadoraImpactoService>();

// ---- IA (Groq) e correção autorizada ----
builder.Services
    .AddOptions<GroqOptions>()
    .Bind(builder.Configuration.GetSection(GroqOptions.SectionName))
    .PostConfigure(o =>
    {
        // Recomendado: user-secrets (Groq:ApiKey). A variável antiga continua valendo.
        if (string.IsNullOrWhiteSpace(o.ApiKey))
            o.ApiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY") ?? string.Empty;
    })
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<IGroqChatClient, GroqChatClient>((sp, client) =>
{
    var o = sp.GetRequiredService<IOptions<GroqOptions>>().Value;
    client.BaseAddress = new Uri(o.BaseUrl.EndsWith('/') ? o.BaseUrl : o.BaseUrl + "/");
    client.Timeout = TimeSpan.FromSeconds(o.TimeoutSegundos);
});

builder.Services.AddScoped<ITranscritorDivergencias, TranscritorDivergencias>();
builder.Services.AddScoped<ErpService>();
builder.Services.AddScoped<EstoqueInicialService>();
builder.Services.AddScoped<UploadAnaliseService>();
builder.Services.AddScoped<TranscritorSomenteTemplate>();
builder.Services.AddScoped<AnalisadorDocumento>();
builder.Services.AddScoped<CorrecaoService>();
builder.Services.AddScoped<DivergenciaService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<DiagnosticoService>();
builder.Services.AddScoped<FechamentoService>();
builder.Services.AddScoped<LeitorErp>();
builder.Services.AddScoped<ResumoPeriodoService>();
builder.Services.AddScoped<RankingService>();
builder.Services.AddScoped<EstoqueService>();
builder.Services.AddScoped<ICatalogoRepository, CatalogoRepository>();
builder.Services.AddScoped<CatalogoService>();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddScoped<ConciliacaoService>();
builder.Services.AddProblemDetails();


builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var permitirQualquerOrigem = builder.Configuration.GetValue<bool>("Cors:PermitirQualquerOrigem");
var origens = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];

if (!permitirQualquerOrigem && !builder.Environment.IsDevelopment() && origens.Length == 0)
    throw new InvalidOperationException("Cors:Origins não configurado e Cors:PermitirQualquerOrigem desligado.");

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    p.WithHeaders("Authorization", "Content-Type")
        .WithMethods("GET", "POST", "PUT", "DELETE")
        .WithExposedHeaders("Content-Disposition")
        .SetPreflightMaxAge(TimeSpan.FromMinutes(10));

    if (permitirQualquerOrigem)
        p.AllowAnyOrigin();
    else
        p.WithOrigins(origens);
}));


builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    o.OnRejected = async (ctx, ct) =>
    {
        if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
            ctx.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retry.TotalSeconds)).ToString();

        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Muitas requisições",
                Detail = "Você fez muitas requisições em pouco tempo. Tente novamente em instantes."
            },
            options: null,
            contentType: "application/problem+json",
            cancellationToken: ct);
    };
    AdicionarPoliticaPorIp(o, "login", permitir: 5, janela: TimeSpan.FromMinutes(1));
    AdicionarPoliticaPorIp(o, "esqueci-senha", permitir: 3, janela: TimeSpan.FromMinutes(10));
    AdicionarPoliticaPorIp(o, "redefinir-senha", permitir: 10, janela: TimeSpan.FromMinutes(10));
    AdicionarPoliticaPorUsuario(o, "conciliacao", permitir: 30, janela: TimeSpan.FromMinutes(1));
    AdicionarPoliticaPorUsuario(o, "ia", permitir: 10, janela: TimeSpan.FromMinutes(1));
    o.AddPolicy("perfil", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
    AdicionarPoliticaPorUsuario(o, "admin", permitir: 30, janela: TimeSpan.FromMinutes(1));
});

var app = builder.Build();

if (usarForwardedHeaders)
    app.UseForwardedHeaders();

app.UseExceptionHandler();

// OpenAPI + Swagger UI: registrados UMA única vez, somente em Development.
// (Antes havia um bloco duplicado fora do if, causando AmbiguousMatchException.)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SurveillanceAPI v1");
    });
}

await DbSeeder.SeedAdminAsync(app.Services, app.Configuration);

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();

app.Use(async (context, next) =>
{
    var pendente = context.User.HasClaim(GeradorTokenJwt.ClaimDeveTrocarSenha, "true");

    if (pendente && !RotaPermitidaComSenhaPendente(context.Request))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Troca de senha obrigatória",
            Detail = "Você está com uma senha temporária. Altere-a para continuar."
        });
        return;
    }

    await next();
});


app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();

app.Run();


static void AdicionarPoliticaPorIp(RateLimiterOptions o, string nome, int permitir, TimeSpan janela) =>
    o.AddPolicy(nome, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitir,
            Window = janela
        }));


static bool SenhaAlteradaDepoisDoToken(Usuario u, DateTime? emitidoEm)
{
    if (u.SenhaAlteradaEm is not { } alteradaEm)
        return false;

    if (emitidoEm is null)
        return true;

    var limite = alteradaEm.Ticks - alteradaEm.Ticks % TimeSpan.TicksPerSecond;
    return emitidoEm.Value.Ticks < limite;
}

static void AdicionarPoliticaPorUsuario(RateLimiterOptions o, string nome, int permitir, TimeSpan janela) =>
    o.AddPolicy(nome, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? ctx.Connection.RemoteIpAddress?.ToString()
            ?? "anon",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = permitir, Window = janela }));

static bool RotaPermitidaComSenhaPendente(HttpRequest r)
{
    var caminho = r.Path.Value?.TrimEnd('/') ?? "";

    if (HttpMethods.IsPost(r.Method)
        && (caminho.Equals("/api/autenticacao/login", StringComparison.OrdinalIgnoreCase)
            || caminho.Equals("/api/autenticacao/esqueci-senha", StringComparison.OrdinalIgnoreCase)
            || caminho.Equals("/api/autenticacao/redefinir-senha", StringComparison.OrdinalIgnoreCase)))
        return true;

    return (HttpMethods.IsPut(r.Method) && caminho.Equals("/api/usuarios/me/senha", StringComparison.OrdinalIgnoreCase))
           || (HttpMethods.IsGet(r.Method) && caminho.Equals("/api/usuarios/me", StringComparison.OrdinalIgnoreCase));
}