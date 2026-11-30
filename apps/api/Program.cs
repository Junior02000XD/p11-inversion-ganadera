using System.Globalization;
using P11.Api.Services;
using P11.Api.Services.Dossiers;
using P11.Api.Services.Finance;
using P11.Api.Services.Operations;
using P11.Api.Services.Rounds;
using P11.Api.Services.Settlements;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Projects;
using P11.Api.Services.Notifications;
using P11.Api.Services.Documents;
using P11.Api.Services.Investments;
using P11.Api.Services.Projects;
using Scalar.AspNetCore;
using P11.Api.Services.Auth;
using P11.Api.Services.Email;
using P11.Api.Services.Files;
using P11.Api.Services.Verification;

// Los formularios con archivos traen los decimales con punto, sin importar el idioma de la máquina.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
    ClavesDesarrollo.Agregar(builder.Configuration, builder.Environment.ContentRootPath);

// Configuración inyectada (en lugar de Singleton): cada sección se valida al arrancar
// y llega a los servicios como IOptions<T>.
OptionsBuilder<T> AgregarOpciones<T>(string seccion) where T : class =>
    builder.Services.AddOptions<T>()
        .Bind(builder.Configuration.GetSection(seccion))
        .ValidateDataAnnotations()
        .ValidateOnStart();

AgregarOpciones<ReglasSeguridadOptions>(ReglasSeguridadOptions.Seccion);
AgregarOpciones<OtpOptions>(OtpOptions.Seccion);
AgregarOpciones<JwtOptions>(JwtOptions.Seccion)
    .Validate(o => JwtOptions.EsClaveDeFirmaValida(o.ClaveFirma), "Jwt:ClaveFirma debe ser una clave en base64 de al menos 32 bytes.");
AgregarOpciones<CorreoOptions>(CorreoOptions.Seccion);
AgregarOpciones<VerificacionOptions>(VerificacionOptions.Seccion);
AgregarOpciones<PlazosOptions>(PlazosOptions.Seccion);
AgregarOpciones<ReglasNegocioOptions>(ReglasNegocioOptions.Seccion);
AgregarOpciones<ArchivosOptions>(ArchivosOptions.Seccion)
    .Validate(o => ArchivosOptions.EsClaveAes256(o.ClaveBase64), "Archivos:ClaveBase64 debe ser una clave AES-256 en base64 (32 bytes).");

// En las pruebas de integración (entorno Testing) la base la registra la fábrica de pruebas.
if (!builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Principal")));

builder.Services.AddIdentityCore<Usuario>()
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<ErroresIdentity>();

// RF-01, RF-02: correo único y confirmado, bloqueo tras N intentos fallidos.
builder.Services.AddOptions<IdentityOptions>()
    .Configure<IOptions<ReglasSeguridadOptions>>((identity, reglas) =>
    {
        var r = reglas.Value;
        identity.User.RequireUniqueEmail = true;
        identity.SignIn.RequireConfirmedEmail = true;
        identity.Password.RequiredLength = r.LongitudMinimaContrasena;
        identity.Lockout.AllowedForNewUsers = true;
        identity.Lockout.MaxFailedAccessAttempts = r.MaxIntentosFallidos;
        identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(r.MinutosBloqueo);
    });

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, opciones) =>
    {
        var jwt = opciones.Value;
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Emisor,
            ValidateAudience = true,
            ValidAudience = jwt.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = TokenJwtService.ObtenerClaveFirma(jwt),
            RequireSignedTokens = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = TokenJwtService.ClaimRol,
            NameClaimType = TokenJwtService.ClaimCorreo,
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddSingleton(TimeProvider.System);

// Decorator: el cifrado (RNF-02) envuelve al almacén en disco, y los reintentos envuelven al SMTP.
builder.Services.AddSingleton<AlmacenDisco>();
builder.Services.AddSingleton<IAlmacenArchivos>(sp =>
    new AlmacenCifrado(sp.GetRequiredService<AlmacenDisco>(), sp.GetRequiredService<IOptions<ArchivosOptions>>()));
builder.Services.AddScoped<CorreoSmtpService>();
builder.Services.AddScoped<ICorreoService>(sp =>
    new CorreoConReintentos(sp.GetRequiredService<CorreoSmtpService>(), sp.GetRequiredService<ILogger<CorreoConReintentos>>()));

// Bridge: hoy los avisos al usuario salen por correo; Telegram o push serían otro ICanalAviso.
builder.Services.AddScoped<ICanalAviso, CanalCorreo>();

// Proxy: quien pide IVisorDocumentos recibe el proxy, que revisa el acceso antes de abrir.
builder.Services.AddScoped<VisorDocumentos>();
builder.Services.AddScoped<IVisorDocumentos, VisorDocumentosProxy>();

builder.Services.AddScoped<OtpService>();
builder.Services.AddScoped<TokenJwtService>();

// Facade (RF-03, RF-04): VerificacionService esconde los pasos de la verificación de identidad.
// Strategy: el verificador es intercambiable; hoy el simulado, mañana el proveedor real.
builder.Services.AddScoped<VerificacionService>();
builder.Services.AddScoped<IVerificadorIdentidad, VerificadorIdentidadSimulado>();

// Factory Method (RF-07): un creador concreto por línea; el selector elige según la ficha.
builder.Services.AddSingleton<CreadorProyecto, CreadorProyectoEngorde>();
builder.Services.AddSingleton<CreadorProyecto, CreadorProyectoLecheria>();
builder.Services.AddSingleton<SelectorCreadorProyecto>();

// Ciclo de vida del proyecto: Chain of Responsibility (requisitos de envío), Command (acciones con bitácora),
// State (transiciones, en el dominio) y Observer (quién se entera de cada cambio).
builder.Services.AddScoped<RequisitosEnvio>();
builder.Services.AddScoped<GestorCicloProyecto>();
builder.Services.AddScoped<IObservadorProyecto, AvisarAlProductor>();
builder.Services.AddScoped<IObservadorProyecto, AvisarALosAnalistas>();

// Quién ve cada proyecto, evidencias, dinero y avisos: los usan todos los casos de uso del Sprint 3.
builder.Services.AddScoped<AccesoProyectos>();
builder.Services.AddScoped<RegistroEvidencias>();
builder.Services.AddScoped<LibroDinero>();
builder.Services.AddScoped<Notificador>();

// Inversión y ronda (RF-13 a RF-17), operación (RF-18 a RF-21), expediente (RF-22) y liquidación (RF-23 a RF-25).
builder.Services.AddScoped<GestorInversiones>();
builder.Services.AddScoped<GestorRondas>();
builder.Services.AddScoped<ControlGanado>();
builder.Services.AddScoped<ArmadorExpediente>();
builder.Services.AddScoped<GestorLiquidaciones>();
builder.Services.AddScoped<IPasarelaPagos, PasarelaSimulada>();

// Reservas, rondas y plazos de reclamo se revisan cada minuto; en las pruebas no corre, porque ahí el reloj lo maneja cada prueba.
if (!builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddHostedService<RevisionPeriodica>();

builder.Services.AddControllers(o => o.Filters.Add<FiltroReglas>())
    // Los enum viajan como texto ("Aprobar"); un número como 7 no se acepta y da 400.
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddOpenApi(o =>
{
    o.AddDocumentTransformer<DocumentoOpenApi>();
    o.AddOperationTransformer<CandadoOpenApi>(); // candado solo en las rutas con [Authorize]
});

var app = builder.Build();

await PrepararBaseDeDatosAsync(app);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // documento en /openapi/v1.json
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "Bovium API v1");
        o.DocumentTitle = "Bovium – Swagger UI";
        o.EnablePersistAuthorization(); // el token pegado en «Authorize» sobrevive a un F5
    }); // Swagger UI en /swagger
    app.MapScalarApiReference(); // la misma documentación en /scalar
}

app.UseHttpsRedirection(); // RNF-02
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static async Task PrepararBaseDeDatosAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
        await db.Database.MigrateAsync();
    else
        await db.Database.EnsureCreatedAsync();
    await SemillaDatos.CargarAsync(scope.ServiceProvider, app.Configuration);
}

public partial class Program;
