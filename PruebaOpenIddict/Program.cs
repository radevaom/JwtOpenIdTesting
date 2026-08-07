using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using OpenIddict.Abstractions;
using PruebaOpenIddict;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");


// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Mi API de Autenticación", Version = "v1" });

    // 1. Definimos el esquema de seguridad como OAuth2 (Flujo de Contraseña)
    c.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Flows = new OpenApiOAuthFlows
        {
            Password = new OpenApiOAuthFlow
            {
                // Esta es la URL de tu controlador que emite los tokens
                TokenUrl = new Uri("/connect/token", UriKind.Relative),

                // Definimos los scopes que tu API soporta
                Scopes = new Dictionary<string, string>
                {
                    { "openid", "Acceso estándar OIDC" },
                    { "profile", "Información de perfil del usuario" },
                    { "api.gestion.read", "Permiso de lectura en la API" }
                }
            }
        }
    });

    // 2. Requerimos este esquema de seguridad a nivel global
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "oauth2"
                }
            },
            new string[] {}
        }
    });
});

// 1. Configurar EF Core
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString);    // Necesario para que OpenIddict gestione sus entidades en EF Core
    options.UseOpenIddict();
});

// 2. Configurar ASP.NET Core Identity
builder.Services.AddIdentity<Usuario, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// 3. Configurar OpenIddict
builder.Services.AddOpenIddict()
    // Capa de Core: le dice a OpenIddict qué DbContext usar
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
               .UseDbContext<ApplicationDbContext>();
    })
    // Capa de Servidor: configura los endpoints y llaves para tu PoC
    // Capa de Servidor: configura los endpoints y llaves para tu PoC
    .AddServer(options =>
    {
        // Activar endpoints de autorización y token
        options.SetAuthorizationEndpointUris("/connect/authorize")
               .SetTokenEndpointUris("/connect/token");

        // ---> LÍNEAS NUEVAS (Habilitar los flujos a nivel servidor) <---
        options.AllowPasswordFlow()
               .AllowClientCredentialsFlow();

        options.RegisterScopes(
            OpenIddictConstants.Scopes.OpenId,
            OpenIddictConstants.Scopes.Profile,
            "api.gestion.read"
        );
        options.DisableAccessTokenEncryption();

        // (Opcional pero recomendado para pruebas sin JWT/PKCE complejos en frontend por ahora)
        // Permite emitir tokens sin requerir un cliente confidencial (sin secret)
        options.AcceptAnonymousClients();

        // Para desarrollo local (PoC), usamos llaves efímeras (en RAM)
        options.AddEphemeralEncryptionKey()
               .AddEphemeralSigningKey();

        // Registrar ASP.NET Core como host y habilitar el pase de solicitudes
        options.UseAspNetCore()
               .EnableAuthorizationEndpointPassthrough()
               .EnableTokenEndpointPassthrough();
    })
    // Capa de Validación (para validar tokens en este mismo servidor si fuera necesario)
    .AddValidation(options =>
    {
        options.UseLocalServer();
        options.UseAspNetCore();
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    context.Database.Migrate();

    var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

    // Verificamos si ya existe el cliente de prueba
    if (await manager.FindByClientIdAsync("postman-client") is null)
    {
        await manager.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = "postman-client",
            ClientSecret = "secret-super-seguro-para-poc", // Solo necesario en flujos confidenciales
            DisplayName = "Cliente de Prueba Postman",

            // Habilitamos los flujos que queremos probar (ej. Client Credentials o Authorization Code)
            Permissions =
            {
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.GrantTypes.ClientCredentials,
                OpenIddictConstants.Permissions.GrantTypes.Password,
                OpenIddictConstants.Permissions.Prefixes.Scope + "openid",
                OpenIddictConstants.Permissions.Prefixes.Scope + "profile",
                OpenIddictConstants.Permissions.Prefixes.Scope + "api.gestion.read"
            }
        });
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
