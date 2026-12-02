using CloudinaryDotNet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Core.Services;
using RealEstate.Infrastructure;
using RealEstate.Infrastructure.Repositories;
using RealEstate.Infrastructure.Services;
using RealEstate.Infrastructure.Payments;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Secrets live in RealEstate.API/.env (git- and docker-ignored), never in appsettings.json.
// Docker gets them as environment variables (VS: DockerfileRunEnvironmentFiles, or
// `docker run --env-file`). For `dotnet run` we read the file here. Real environment
// variables still win over the file.
// ---------------------------------------------------------------------------
var envFile = Path.Combine(builder.Environment.ContentRootPath, ".env");
if (File.Exists(envFile))
{
    var fromFile = new Dictionary<string, string?>();
    foreach (var rawLine in File.ReadAllLines(envFile))
    {
        var line = rawLine.Trim();
        if (line.Length == 0 || line.StartsWith('#')) continue;
        var eq = line.IndexOf('=');
        if (eq <= 0) continue;
        var key = line[..eq].Trim().Replace("__", ":");
        var value = line[(eq + 1)..].Trim().Trim('"');
        fromFile[key] = value;
    }
    builder.Configuration.AddInMemoryCollection(fromFile);
    builder.Configuration.AddEnvironmentVariables();
}

// Fail fast with a clear message instead of a NullReferenceException deep in startup
var missingSettings = new[]
    {
        "ConnectionStrings:DefaultConnection",
        "Jwt:Key", "Jwt:Issuer", "Jwt:Audience",
        "Cloudinary:CloudName", "Cloudinary:ApiKey", "Cloudinary:ApiSecret"
    }
    .Where(k => string.IsNullOrWhiteSpace(builder.Configuration[k]))
    .ToList();
if (missingSettings.Count > 0)
    throw new InvalidOperationException(
        "Missing configuration: " + string.Join(", ", missingSettings) +
        ". Put them in RealEstate.API/.env (e.g. Jwt__Key=...) or pass them as environment variables.");
if (Encoding.UTF8.GetByteCount(builder.Configuration["Jwt:Key"]!) < 32)
    throw new InvalidOperationException("Jwt:Key must be at least 32 characters long.");

// Database
builder.Services.AddDbContext<RealEstateDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAgentService, AgentService>();
builder.Services.AddScoped<IBuilderService, BuilderService>();
builder.Services.AddScoped<IPropertyService, PropertyService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IAgentManagementService, AgentManagementService>();
builder.Services.AddScoped<IBuilderManagementService, BuilderManagementService>();

// Packages & Stripe payments (keys come from the "Stripe" config section — use dotnet user-secrets)
builder.Services.AddHttpClient<StripeClient>(c =>
{
    c.BaseAddress = new Uri("https://api.stripe.com/");
    c.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IBillingAdminService, BillingAdminService>();
builder.Services.AddScoped<IBuilderVerificationService, BuilderVerificationService>();

builder.Services.AddScoped<JwtTokenGenerator>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAgentRepository, AgentRepository>();
builder.Services.AddScoped<IBuilderRepository, BuilderRepository>();
builder.Services.AddScoped<IPropertyRepository, PropertyRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();

// Controllers & Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Session & Caching
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddSingleton(x =>
{
    var config = builder.Configuration.GetSection("Cloudinary").Get<CloudinarySettings>();
    var account = new Account(config.CloudName, config.ApiKey, config.ApiSecret);
    return new Cloudinary(account);
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)
            )
        };

        // A token stays valid for up to Jwt:DurationInMinutes. Reject it as soon as an admin
        // deactivates (or deletes) the account instead of waiting for it to expire.
        // The result is cached for 30 seconds so this isn't a DB query on every request.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var claim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)
                            ?? context.Principal?.FindFirst("sub");
                if (claim == null || !int.TryParse(claim.Value, out var userId))
                {
                    context.Fail("Invalid token");
                    return;
                }

                var services = context.HttpContext.RequestServices;
                var cache = services.GetRequiredService<IMemoryCache>();
                var isActive = await cache.GetOrCreateAsync($"user-active:{userId}", async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
                    var db = services.GetRequiredService<RealEstateDbContext>();
                    return await db.Users.AsNoTracking()
                        .Where(u => u.UserID == userId)
                        .Select(u => (bool?)u.IsActive)
                        .FirstOrDefaultAsync() ?? false;
                });

                if (!isActive)
                    context.Fail("This account has been deactivated");
            }
        };
    });
builder.Services.AddMemoryCache();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNextJs", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://localhost:3001",
                "https://5dtqcp8m-3000.asse.devtunnels.ms"
              )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "RealEstate API", Version = "v1" });

    // Add JWT Bearer auth
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token like: Bearer {token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            new string[] {}
        }
    });
});

// Build app
var app = builder.Build();

// Middleware
app.UseSession();
app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseCors("AllowNextJs");
app.UseAuthentication();
app.UseAuthorization();

// Map controllers
app.MapControllers();

// Run
app.Run();
