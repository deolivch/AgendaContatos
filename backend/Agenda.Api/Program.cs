using System.Text;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Agenda.Api;
using Agenda.Api.Auth;
using Agenda.Api.CQRS;
using Agenda.Api.Data;
using Agenda.Api.Messaging;
using Agenda.Api.Repositories;
using Agenda.Api.Services;
using Agenda.Api.Validators;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("agenda-api", serviceVersion: "1.0.0"))
    .WithTracing(tracing => tracing
        .AddSource(Agenda.Api.Messaging.OutboxRelay.ActivitySourceName)
        .AddAspNetCoreInstrumentation(options => options.RecordException = true)
        .AddHttpClientInstrumentation(options => options.RecordException = true)
        .AddOtlpExporter(options => options.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"] ?? "http://tempo:4317")));
var mongoConnection = builder.Configuration.GetConnectionString("MongoDb") ?? "mongodb://localhost:27017";
var mongoDatabase = builder.Configuration["MongoDb:Database"] ?? "agenda";
var signingKey = builder.Configuration["Auth:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
    throw new InvalidOperationException("Auth:SigningKey must be configured with at least 32 bytes.");
if (string.IsNullOrWhiteSpace(builder.Configuration["Auth:Username"]) || string.IsNullOrWhiteSpace(builder.Configuration["Auth:Password"]) || string.IsNullOrWhiteSpace(builder.Configuration["Auth:Issuer"]) || string.IsNullOrWhiteSpace(builder.Configuration["Auth:Audience"]))
    throw new InvalidOperationException("Auth:Username and Auth:Password must be configured.");
var metricsToken = builder.Configuration["Metrics:BearerToken"];
if (string.IsNullOrWhiteSpace(metricsToken) || Encoding.UTF8.GetByteCount(metricsToken) < 32)
    throw new InvalidOperationException("Metrics:BearerToken must be configured with at least 32 bytes.");
var expectedMetricsAuthorization = Encoding.UTF8.GetBytes($"Bearer {metricsToken}");

builder.Services.AddHealthChecks()
    .AddCheck<MongoHealthCheck>("mongodb", tags: new[] { "ready" })
    .AddCheck<RabbitMqHealthCheck>("rabbitmq", tags: new[] { "ready" });
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization", Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer", BearerFormat = "JWT", In = Microsoft.OpenApi.Models.ParameterLocation.Header
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.Models.OpenApiSecurityScheme { Reference = new Microsoft.OpenApi.Models.OpenApiReference { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
    });
});
builder.Services.AddCors(options => options.AddPolicy("frontend", policy => policy
    .WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5173")
    .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context =>
    RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
    }));
});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = builder.Configuration["Auth:Issuer"],
        ValidateAudience = true, ValidAudience = builder.Configuration["Auth:Audience"],
        ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnection));
builder.Services.AddDbContext<AgendaDbContext>((services, options) => options.UseMongoDB(services.GetRequiredService<IMongoClient>(), mongoDatabase));
builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
builder.Services.AddSingleton<OutboxStore>();
builder.Services.AddSingleton<MongoEventInbox>();
builder.Services.AddHostedService<OutboxRelay>();
builder.Services.AddScoped<ContactRepository>();
builder.Services.AddScoped<IContactReadRepository>(services => services.GetRequiredService<ContactRepository>());
builder.Services.AddScoped<IContactWriteRepository>(services => services.GetRequiredService<ContactRepository>());
builder.Services.AddScoped<IContactReadService, ContactReadService>();
builder.Services.AddScoped<IContactWriteService, ContactWriteService>();
builder.Services.AddScoped<IDispatcher, Dispatcher>();
builder.Services.AddScoped<IRequestHandler<GetContactsQuery, IReadOnlyList<Agenda.Api.DTOs.ContactResponse>>, GetContactsHandler>();
builder.Services.AddScoped<IRequestHandler<GetContactQuery, Agenda.Api.DTOs.ContactResponse?>, GetContactHandler>();
builder.Services.AddScoped<IRequestHandler<CreateContactCommand, Agenda.Api.DTOs.ContactResponse>, CreateContactHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateContactCommand, Agenda.Api.DTOs.ContactResponse?>, UpdateContactHandler>();
builder.Services.AddScoped<IRequestHandler<PatchContactCommand, Agenda.Api.DTOs.ContactResponse?>, PatchContactHandler>();
builder.Services.AddScoped<IRequestHandler<DeleteContactCommand, bool>, DeleteContactHandler>();
builder.Services.AddScoped<IValidator<Agenda.Api.DTOs.CreateContactRequest>, CreateContactValidator>();
builder.Services.AddScoped<IValidator<Agenda.Api.DTOs.UpdateContactRequest>, UpdateContactValidator>();
builder.Services.AddScoped<IValidator<Agenda.Api.DTOs.PatchContactRequest>, PatchContactValidator>();

var app = builder.Build();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseCors("frontend");
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/metrics"))
    {
        var suppliedAuthorization = Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString());
        if (suppliedAuthorization.Length != expectedMetricsAuthorization.Length ||
            !CryptographicOperations.FixedTimeEquals(suppliedAuthorization, expectedMetricsAuthorization))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
    }

    await next();
});
app.UseRateLimiter();
app.UseHttpMetrics();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();
app.MapMetrics().AllowAnonymous();
app.Run();

public partial class Program { }
