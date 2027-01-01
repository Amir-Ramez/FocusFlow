using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Text;
using FocusFlow.Api.Configuration;
using FocusFlow.Api.Data;
using FocusFlow.Api.Models;
using FocusFlow.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddCors(options => {
    options.AddPolicy("Frontend", policy => {
        policy
            .SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && (uri.Host == "localhost" || uri.Host == "127.0.0.1"))
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentityCore<User>(options => {
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<AppDbContext>();

var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>();

if (jwtSettings is null || string.IsNullOrWhiteSpace(jwtSettings.Key)) {
    throw new InvalidOperationException(
        "JWT signing key is not configured. Set Jwt:Key with user secrets " +
        "or the Jwt__Key environment variable.");
}

if (jwtSettings.Key.Length < 32) {
    throw new InvalidOperationException(
        "Jwt:Key must be at least 32 characters long.");
}

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => {
        options.MapInboundClaims = true;
        options.TokenValidationParameters = new TokenValidationParameters {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();
builder.Services.Configure<AssistantServiceSettings>(
    builder.Configuration.GetSection(AssistantServiceSettings.SectionName));
builder.Services.PostConfigure<AssistantServiceSettings>(settings => {
    if (string.IsNullOrWhiteSpace(settings.ApiKey)) {
        settings.ApiKey = Environment.GetEnvironmentVariable("AI_SERVICE_API_KEY")
            ?? string.Empty;
    }

    if (string.IsNullOrWhiteSpace(settings.ExtractionBaseUrl))
        settings.ExtractionBaseUrl = "http://localhost:8000/";
    if (string.IsNullOrWhiteSpace(settings.DecisionBaseUrl))
        settings.DecisionBaseUrl = "http://localhost:8001/";
});

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IGoalService, GoalService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddHttpClient<AssistantClientService>(client => {
    client.Timeout = TimeSpan.FromSeconds(60);
});
builder.Services.AddScoped<TaskExtractionService>();

builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context =>
    RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1)
        }));
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            _ => new FixedWindowRateLimiterOptions {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1)
            }));
});

builder.Services.AddProblemDetails();
var app = builder.Build();
app.UseExceptionHandler();

var assistantSettings = app.Services
    .GetRequiredService<Microsoft.Extensions.Options.IOptions<AssistantServiceSettings>>()
    .Value;

if (string.IsNullOrWhiteSpace(assistantSettings.ApiKey)) {
    throw new InvalidOperationException(
        "AI service API key is not configured. Set AssistantService:ApiKey " +
        "with user secrets or the AI_SERVICE_API_KEY environment variable.");
}


if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

app.UseCors("Frontend");
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();
