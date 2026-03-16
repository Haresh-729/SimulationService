using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SimulationService.Data;
using SimulationService.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Services ────────────────────────────────────────────────────────────────

builder.Services.AddSingleton<DataStore>();      // in-memory store (singleton = shared state)
builder.Services.AddScoped<JwtService>();

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
        opts.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()));

// ─── JWT Authentication ───────────────────────────────────────────────────────

var jwtKey = builder.Configuration["Jwt:Key"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew                = TimeSpan.Zero,
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = ctx =>
            {
                ctx.Response.StatusCode  = 401;
                ctx.Response.ContentType = "application/json";
                return ctx.Response.WriteAsync(
                    """{"success":false,"message":"Invalid or expired token","data":null,"statusCode":401}""");
            },
            OnForbidden = ctx =>
            {
                ctx.Response.StatusCode  = 403;
                ctx.Response.ContentType = "application/json";
                return ctx.Response.WriteAsync(
                    """{"success":false,"message":"Insufficient permissions","data":null,"statusCode":403}""");
            },
        };
    });

builder.Services.AddAuthorization();

// ─── Swagger ─────────────────────────────────────────────────────────────────

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "SimulationService API",
        Version     = "v1",
        Description = "Simulation microservice for APISIX gateway testing. " +
                      "Login at /api/auth/login to get a JWT token.",
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Enter your JWT token. Example: Bearer eyJhbGci...",
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ─── CORS (permissive for simulation) ────────────────────────────────────────

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

// ─── Build ───────────────────────────────────────────────────────────────────

var app = builder.Build();

// ─── Middleware Pipeline ──────────────────────────────────────────────────────

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SimulationService v1");
    c.RoutePrefix = "swagger";
    c.DocumentTitle = "SimulationService API";
});

app.UseCors();

// Request logging middleware
app.Use(async (ctx, next) =>
{
    var logger = ctx.RequestServices.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("[{Method}] {Path} — {IP}",
        ctx.Request.Method,
        ctx.Request.Path,
        ctx.Connection.RemoteIpAddress);
    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Root redirect to Swagger
app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous();

// ─── Startup Banner ───────────────────────────────────────────────────────────

var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("╔══════════════════════════════════════════╗");
logger.LogInformation("║       SimulationService  v1.0.0          ║");
logger.LogInformation("╠══════════════════════════════════════════╣");
logger.LogInformation("║  Swagger  → http://localhost:5050/swagger ║");
logger.LogInformation("║  Health   → http://localhost:5050/api/health");
logger.LogInformation("╠══════════════════════════════════════════╣");
logger.LogInformation("║  Credentials:                            ║");
logger.LogInformation("║    admin / admin123  (role: admin)       ║");
logger.LogInformation("║    alice / alice123  (role: user)        ║");
logger.LogInformation("║    bob   / bob123    (role: user)        ║");
logger.LogInformation("╚══════════════════════════════════════════╝");

app.Run();
