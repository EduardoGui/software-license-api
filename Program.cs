using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SoftwareLicense.Api.Data;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Middleware;
using SoftwareLicense.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Render injeta a porta a escutar via variável de ambiente PORT (não usa ASPNETCORE_URLS).
// Em dev local a variável não existe, então o Kestrel mantém o comportamento padrão.
var portRender = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portRender))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{portRender}");
}

const string CorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

// Add services to the container.

builder.Services.AddControllers(options =>
{
    options.Filters.Add(new AuthorizeFilter());
});
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var mensagem = context.ModelState
            .SelectMany(e => e.Value?.Errors ?? [])
            .Select(e => e.ErrorMessage)
            .FirstOrDefault() ?? "Dados inválidos.";

        return new BadRequestObjectResult(new { message = mensagem });
    };
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe apenas o token (sem o prefixo 'Bearer').",
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentityCore<ApplicationUser>(identity => AuthService.ConfigurarBloqueioPorTentativas(identity.Lockout))
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Configuração 'Jwt:Secret' não encontrada. Defina via dotnet user-secrets.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SoftwareLicenseApi";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };

        // O token dura 8h: sem esta checagem, quem foi desligado ou bloqueado continuaria
        // entrando até ele expirar. O resultado fica em cache curto por conta (1 consulta/30s).
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var contaId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                if (string.IsNullOrEmpty(contaId))
                {
                    context.Fail("Token sem identificação da conta.");
                    return;
                }

                var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
                var pode = await cache.GetOrCreateAsync($"conta-acesso:{contaId}", async entrada =>
                {
                    entrada.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
                    var validador = context.HttpContext.RequestServices.GetRequiredService<ContaAcessoValidador>();
                    return await validador.PodeAcessarAsync(contaId);
                });

                if (!pode)
                {
                    context.Fail("Conta bloqueada ou colaborador desligado.");
                }
            },
        };
    });
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ContaAcessoValidador>();
builder.Services.AddAuthorization();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<ILicencaService, LicencaService>();
builder.Services.AddScoped<IMovimentacaoService, MovimentacaoService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAcessoService, AcessoService>();
if (!string.IsNullOrWhiteSpace(builder.Configuration["Brevo:ApiKey"]))
{
    builder.Services.AddHttpClient<IEmailSender, BrevoApiEmailSender>();
}
else
{
    builder.Services.AddScoped<IEmailSender, LogEmailSender>();
}
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ITimelineService, TimelineService>();
builder.Services.AddScoped<ITipoEquipamentoService, TipoEquipamentoService>();
builder.Services.AddScoped<INotaFiscalEntradaService, NotaFiscalEntradaService>();
builder.Services.AddScoped<IEquipamentoService, EquipamentoService>();
builder.Services.AddScoped<IEquipamentoAlocacaoService, EquipamentoAlocacaoService>();
builder.Services.AddScoped<ITipoPatrimonioService, TipoPatrimonioService>();
builder.Services.AddScoped<IPatrimonioItemService, PatrimonioItemService>();
builder.Services.AddScoped<IRelatorioMensalLocacaoService, RelatorioMensalLocacaoService>();
builder.Services.AddScoped<IEspelhoLocacaoService, EspelhoLocacaoService>();
builder.Services.AddScoped<ILocacaoCadastrosService, LocacaoCadastrosService>();
builder.Services.AddScoped<IBaseDadosEngenhariaService, BaseDadosEngenhariaService>();
builder.Services.AddScoped<IRelatorioMensalCustoLicencasService, RelatorioMensalCustoLicencasService>();
builder.Services.AddScoped<ISetorService, SetorService>();
builder.Services.AddScoped<IUnidadeOrcamentariaService, UnidadeOrcamentariaService>();
builder.Services.AddScoped<IFeriadoService, FeriadoService>();
builder.Services.AddScoped<IPoliticaFeriasService, PoliticaFeriasService>();
builder.Services.AddScoped<IPeriodoFeriasService, PeriodoFeriasService>();
builder.Services.AddScoped<IProgramacaoFeriasService, ProgramacaoFeriasService>();
builder.Services.AddScoped<IRecessoCorporativoService, RecessoCorporativoService>();
builder.Services.AddScoped<IFeriasConsolidadoService, FeriasConsolidadoService>();
builder.Services.AddScoped<IFeriasAcompanhamentoService, FeriasAcompanhamentoService>();
builder.Services.AddScoped<ITipoDespesaService, TipoDespesaService>();
builder.Services.AddScoped<ILocalService, LocalService>();
builder.Services.AddScoped<IReembolsoDespesaService, ReembolsoDespesaService>();
builder.Services.AddScoped<IEmailNotificacaoReembolsoService, EmailNotificacaoReembolsoService>();
builder.Services.AddScoped<IEmailPagamentoFinanceiroService, EmailPagamentoFinanceiroService>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<IEmpresaPjService, EmpresaPjService>();
builder.Services.AddScoped<IPlanoSaudeCustoService, PlanoSaudeCustoService>();
builder.Services.AddScoped<IPlanoSaudeImportacaoService, PlanoSaudeImportacaoService>();
builder.Services.AddScoped<IPlanoSaudeCoparticipacaoImportacaoService, PlanoSaudeCoparticipacaoImportacaoService>();
builder.Services.AddScoped<IRelatorioMensalPlanoSaudeService, RelatorioMensalPlanoSaudeService>();
builder.Services.AddScoped<INotaDebitoPjService, NotaDebitoPjService>();
builder.Services.AddScoped<IFaturaOperadoraSaudeService, FaturaOperadoraSaudeService>();
builder.Services.AddScoped<IFornecedorService, FornecedorService>();
builder.Services.AddScoped<IContratoService, ContratoService>();
builder.Services.AddScoped<IRelatorioValidacaoContratosService, RelatorioValidacaoContratosService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IEscopoAcesso, EscopoAcessoHttp>();
builder.Services.AddScoped<IOrdemCompraService, OrdemCompraService>();
builder.Services.AddScoped<IDespesaAvulsaService, DespesaAvulsaService>();
builder.Services.AddScoped<IObrigacaoService, ObrigacaoService>();
builder.Services.AddScoped<ISolicitacaoPagamentoService, SolicitacaoPagamentoService>();
builder.Services.AddScoped<ITarefaRecorrenteService, TarefaRecorrenteService>();
builder.Services.AddScoped<ITarefaOcorrenciaService, TarefaOcorrenciaService>();
builder.Services.AddScoped<ICampanhaEntregaService, CampanhaEntregaService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
});

// Limita tentativas de login/definição de senha por IP — o bloqueio do Identity nunca é
// acionado (AuthService confere a senha direto via CheckPasswordAsync, sem passar pelo
// SignInManager), então esse é o único freio contra força bruta/credential stuffing hoje.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
    // Endpoint público de confirmação de entrega (Controle de Entregas) - limite um pouco mais
    // folgado que o de login, já que o uso legítimo aqui é "uma pessoa abrindo o próprio link".
    options.AddPolicy("recebimento", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Idempotente (só cria a conta se o banco estiver sem nenhum usuário de acesso ainda) - roda em
// qualquer ambiente, não é "dado de teste", é o bootstrap necessário pra existir login em um
// banco novo (ex.: primeiro deploy em produção).
await SeedAdminAsync(app);

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseCors(CorsPolicy);

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();

static async Task SeedAdminAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    foreach (var papel in new[] { Roles.Administrador, Roles.Colaborador, Roles.Administrativo })
    {
        if (!await roleManager.RoleExistsAsync(papel))
        {
            await roleManager.CreateAsync(new IdentityRole(papel));
        }
    }

    var adminEmail = app.Configuration["Seed:AdminEmail"];

    if (userManager.Users.Any())
    {
        // Banco de dev pré-existente: garante que o admin já cadastrado (de antes das roles
        // existirem) receba a role Administrador, sem duplicar a conta.
        var existente = !string.IsNullOrWhiteSpace(adminEmail) ? await userManager.FindByEmailAsync(adminEmail) : null;
        if (existente is not null && !await userManager.IsInRoleAsync(existente, Roles.Administrador))
        {
            await userManager.AddToRoleAsync(existente, Roles.Administrador);
            logger.LogInformation("Role {Role} atribuída ao usuário administrador existente {Email}", Roles.Administrador, adminEmail);
        }

        return;
    }

    var adminPassword = app.Configuration["Seed:AdminPassword"];
    if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
    {
        logger.LogWarning("Seed:AdminEmail/Seed:AdminPassword não configurados — nenhum usuário de acesso foi criado.");
        return;
    }

    var admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
    var resultado = await userManager.CreateAsync(admin, adminPassword);
    if (resultado.Succeeded)
    {
        await userManager.AddToRoleAsync(admin, Roles.Administrador);
        logger.LogInformation("Usuário administrador {Email} criado (seed de desenvolvimento)", adminEmail);
    }
    else
    {
        logger.LogWarning("Falha ao criar usuário administrador: {Erros}", string.Join(", ", resultado.Errors.Select(e => e.Description)));
    }
}
