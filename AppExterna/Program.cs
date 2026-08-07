using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// =========================================================================
// 1. CONFIGURACIÓN DE SWAGGER (Capa de Presentación para Pruebas)
// =========================================================================
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Tercera App (API de Negocio)", Version = "v1" });

    // Agregamos el botón "Authorize" para pegar el token del Servidor Auth
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Autorización JWT usando el esquema Bearer. \r\n\r\n Ingresa 'Bearer' [espacio] y luego tu token en la caja de texto.\r\n\r\nEjemplo: 'Bearer eyJhbGci...'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// =========================================================================
// 2. CONFIGURACIÓN DEL SSO (Capa de Seguridad Matemática / OIDC)
// =========================================================================
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // 1. La URL de tu proyecto OpenIddict (Asegúrate de que el puerto coincida con tu Servidor Auth)
        options.Authority = "https://localhost:7186";

        // 2. Validaciones criptográficas
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = "https://localhost:7186/"
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// =========================================================================
// 3. ACTIVAR MIDDLEWARES Y PIPELINE HTTP
// =========================================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// El orden aquí es vital: Primero autentica, luego autoriza
app.UseAuthentication();
app.UseAuthorization();

// =========================================================================
// 4. ENDPOINT PROTEGIDO DE PRUEBA
// =========================================================================
app.MapGet("/api/tercera-app/datos", (System.Security.Claims.ClaimsPrincipal user) =>
{
    // Extraemos el claim del nombre o email que inyectamos desde Identity/OpenIddict
    var email = user.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? user.Identity?.Name;

    return Results.Ok(new
    {
        Mensaje = "¡Éxito! Esta 3ra App validó tu token matemáticamente desde Swagger.",
        Usuario = email
    });
}).RequireAuthorization(); // <- Este atributo obliga a validar la firma del JWT

app.Run();