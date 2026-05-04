using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using DependencyInjection;

using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;
using System.Text;
using WB.API.Hubs;
using WB.Application.Interfaces;
using WB.Application.UseCases;
using WB.Domain.Entities;
using WB.Infrastructure.Interfaces;
using WB.Infrastructure.Services;
using WB.Infrastructure.Simulators;
using WB.Persistence;
using WB.Persistence.Repositories;

var builder = WebApplication.CreateBuilder(args);

// ═══════════════════════════════════════════════════════
// 1. BASE DE DONNÉES
// ═══════════════════════════════════════════════════════
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly("WB.Persistence") // Les migrations sont dans WB.Persistence
    ));

// ═══════════════════════════════════════════════════════
// 2. ASP.NET IDENTITY (gestion utilisateurs + rôles)
// ═══════════════════════════════════════════════════════
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    // Options de mot de passe (adapter selon les besoins du projet)
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>() // Stocke dans notre BD
.AddDefaultTokenProviders();

// ═══════════════════════════════════════════════════════
// 3. AUTHENTIFICATION JWT
// ═══════════════════════════════════════════════════════
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key manquant dans appsettings.json");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true, // Vérifie l'expiration
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
                                       Encoding.UTF8.GetBytes(jwtKey))
    };

    // ⚠️ Nécessaire pour SignalR — le token est dans la query string
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var token = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(token) && path.StartsWithSegments("/hubs"))
                context.Token = token;
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// ═══════════════════════════════════════════════════════
// 4. REPOSITORIES (Scoped = une instance par requête HTTP)
// ═══════════════════════════════════════════════════════
builder.Services.AddScoped<IWeighingRepository, WeighingRepository>();

// ═══════════════════════════════════════════════════════
// 5. USE CASES (Scoped = créés à chaque requête)
// ═══════════════════════════════════════════════════════
builder.Services.AddScoped<StartWeighingUseCase>();
builder.Services.AddScoped<GetDashboardStatsUseCase>();

// ═══════════════════════════════════════════════════════
// 6. SERVICES & SIMULATEURS
//    Singleton = une seule instance pour toute l'application
//    Pourquoi Singleton pour les simulateurs ?
//    Car ils gardent un état interne (le poids en cours de stabilisation)
//    qu'il faut partager entre toutes les requêtes.
// ═══════════════════════════════════════════════════════
builder.Services.AddSingleton<IWeightReader, WeightSimulator>();
builder.Services.AddSingleton<IZodiacService, ZodiacSimulator>();
builder.Services.AddScoped<ITokenService, TokenService>();

// ═══════════════════════════════════════════════════════
// 7. SIGNALR (temps réel)
// ═══════════════════════════════════════════════════════
builder.Services.AddSignalR();

// ═══════════════════════════════════════════════════════
// 8. CONTROLLERS + SWAGGER
// ═══════════════════════════════════════════════════════
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddScoped<IDualContainerRepository, DualContainerRepository>();
builder.Services.AddScoped<IDualContainerWeighingService, DualContainerWeighingService>();
// Swagger configuré pour accepter les tokens JWT (pour tester dans le navigateur)
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WeighBridge API",
        Version = "v1",
        Description = "API du système de pont bascule — DP World Alger"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Token. Entrer : Bearer {votre_token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {{
        new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id   = "Bearer"
            }
        },
        Array.Empty<string>()
    }});
});

// ═══════════════════════════════════════════════════════
// 9. CORS (autorise le Blazor à appeler l'API)
// ═══════════════════════════════════════════════════════
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// ═══════════════════════════════════════════════════════
// PIPELINE (ordre important !)
// ═══════════════════════════════════════════════════════
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "WeighBridge API v1");
        c.RoutePrefix = string.Empty; // Swagger à la racine : http://localhost:5000
    });
}

app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseAuthentication(); // ⚠️ Authentication AVANT Authorization
app.UseAuthorization();
app.MapControllers();
app.MapHub<WeighingHub>("/hubs/weighing"); // Route du hub SignalR

// ═══════════════════════════════════════════════════════
// SEED — Créer les rôles et l'admin par défaut au démarrage
// ═══════════════════════════════════════════════════════
await SeedDatabase(app);

app.Run();

// ── Fonction pour initialiser la base de données ──────────────────────────
async Task SeedDatabase(WebApplication application)
{
    using var scope = application.Services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

    // Créer les 3 rôles s'ils n'existent pas
    string[] roles = ["Admin", "Operator", "Commercial"];
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Créer un admin par défaut si aucun n'existe
    if (await userManager.FindByNameAsync("admin") is null)
    {
        var admin = new AppUser
        {
            UserName = "admin",
            Email = "admin@dpworld-alger.dz",
            FullName = "Administrateur Système",
            WeighBridgeId = "WB1",
            IsActive = true
        };

        var result = await userManager.CreateAsync(admin, "Admin@1234");
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, "Admin");
    }

    // Créer un opérateur de test
    if (await userManager.FindByNameAsync("operator1") is null)
    {
        var op = new AppUser
        {
            UserName = "operator1",
            Email = "op1@dpworld-alger.dz",
            FullName = "Ahmed Kaci",
            WeighBridgeId = "WB1",
            IsActive = true
        };

        var result = await userManager.CreateAsync(op, "Operator@1234");
        if (result.Succeeded)
            await userManager.AddToRoleAsync(op, "Operator");
    }
}