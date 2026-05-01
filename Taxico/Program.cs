using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using StackExchange.Redis;
using Taxico.BackgroundServices;
using Taxico.Data;
using Taxico.Hubs;
using Taxico.Middleware;
using Taxico.Services;
using Taxico.Services.Interfaces;

// ── Serilog ──────────────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .AddJsonFile("appsettings.json")
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", true)
        .Build())
    .Enrich.FromLogContext()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    // ── Database ─────────────────────────────────────────────────────────────
    builder.Services.AddDbContext<TaxicoDbContext>(options =>
        options.UseNpgsql(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            o => o.UseNetTopologySuite()
        )
    );

    // ── Redis ─────────────────────────────────────────────────────────────────
    var redisConn = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
    builder.Services.AddSingleton<IConnectionMultiplexer>(
        ConnectionMultiplexer.Connect(redisConn));

    // ── JWT Auth ──────────────────────────────────────────────────────────────
    var jwtSecret = builder.Configuration["Jwt:Secret"]
        ?? throw new InvalidOperationException("Jwt:Secret yapılandırması eksik.");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            // Allow JWT via SignalR query string
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = ctx =>
                {
                    var token = ctx.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(token) &&
                        ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    {
                        ctx.Token = token;
                    }
                    return Task.CompletedTask;
                }
            };
        });

    builder.Services.AddAuthorization();

    // ── SignalR ───────────────────────────────────────────────────────────────
    builder.Services.AddSignalR()
        .AddStackExchangeRedis(redisConn, opts =>
        {
            opts.Configuration.ChannelPrefix = RedisChannel.Literal("taxico");
        });

    // ── HTTP Clients ──────────────────────────────────────────────────────────
    builder.Services.AddHttpClient("OneSignal", client =>
    {
        client.BaseAddress = new Uri("https://onesignal.com/api/v1/");
        client.DefaultRequestHeaders.Add("Authorization",
            $"Basic {builder.Configuration["OneSignal:RestApiKey"]}");
    });

    // ── Services ──────────────────────────────────────────────────────────────
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    builder.Services.AddScoped<IJwtService, JwtService>();
    builder.Services.AddScoped<IOtpService, OtpService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IDriverLocationService, DriverLocationService>();
    builder.Services.AddScoped<IFareCalculationService, FareCalculationService>();
    builder.Services.AddScoped<IRouteCompatibilityService, RouteCompatibilityService>();
    builder.Services.AddScoped<INotificationService, NotificationService>();
    builder.Services.AddScoped<IRevenueCatWebhookService, RevenueCatWebhookService>();
    builder.Services.AddScoped<RideService>();
    builder.Services.AddScoped<ShareRequestService>();

    // ── Background Services ───────────────────────────────────────────────────
    builder.Services.AddHostedService<ShareRequestTimeoutService>();
    builder.Services.AddHostedService<DriverLocationCleanupService>();

    // ── OpenAPI / Scalar ──────────────────────────────────────────────────────
    builder.Services.AddControllers()
        .AddJsonOptions(opts =>
            opts.JsonSerializerOptions.PropertyNamingPolicy =
                System.Text.Json.JsonNamingPolicy.CamelCase);

    builder.Services.AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, context, ct) =>
        {
            document.Components ??= new Microsoft.OpenApi.OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, Microsoft.OpenApi.IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new Microsoft.OpenApi.OpenApiSecurityScheme
            {
                Type = Microsoft.OpenApi.SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "JWT token'ınızı aşağıya girin (Bearer prefix olmadan)"
            };
            return Task.CompletedTask;
        });

        options.AddOperationTransformer((operation, context, ct) =>
        {
            var hasAuthorize = context.Description.ActionDescriptor.EndpointMetadata
                .OfType<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
                .Any();

            if (hasAuthorize)
            {
                operation.Security =
                [
                    new Microsoft.OpenApi.OpenApiSecurityRequirement
                    {
                        [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer", null, null)] = []
                    }
                ];
            }
            return Task.CompletedTask;
        });
    });

    // ── CORS ──────────────────────────────────────────────────────────────────
    builder.Services.AddCors(opts =>
        opts.AddDefaultPolicy(policy =>
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

    // ── App Pipeline ──────────────────────────────────────────────────────────
    var app = builder.Build();

    app.UseMiddleware<ExceptionMiddleware>();

    app.MapOpenApi();
    app.MapScalarApiReference(opts =>
    {
        opts.Title = "Taxico API";
        opts.Theme = ScalarTheme.Default;
        opts.AddPreferredSecuritySchemes("Bearer");
        opts.AddHttpAuthentication("Bearer", bearer =>
        {
            bearer.Token = "";
        });
    });

    app.UseSerilogRequestLogging();
    app.UseCors();
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHub<RideHub>("/hubs/ride");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Uygulama başlatılamadı.");
}
finally
{
    Log.CloseAndFlush();
}
