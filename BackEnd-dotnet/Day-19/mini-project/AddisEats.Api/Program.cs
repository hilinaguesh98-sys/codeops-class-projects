using System.Reflection;
using AddisEats.Api.Options;
using AddisEats.Api.Services;
using AddisEats.Api.OpenApi;
using System.Text.Json.Serialization;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using AddisEats.Api.Models;
using Microsoft.OpenApi.Models;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using AddisEats.Api.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter(
    "Microsoft.AspNetCore.HttpsPolicy.HttpsRedirectionMiddleware",
    LogLevel.None);
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = ApiLimits.MaxRequestBodyBytes;
    options.Limits.MaxRequestLineSize = 8_192;
});
builder.Services.Configure<IISServerOptions>(options =>
    options.MaxRequestBodySize = ApiLimits.MaxRequestBodyBytes);
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = ApiLimits.MaxRequestBodyBytes;
    options.ValueCountLimit = 32;
    options.ValueLengthLimit = 4_096;
    options.KeyLengthLimit = 256;
});
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = false;
    options.Preload = false;
});

// Add services to the container.

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<AuditActionFilter>();
        options.MaxModelBindingCollectionSize = ApiLimits.MaxPageSize;
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.MaxDepth = 32;
    });
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problem = AddisEats.Api.Models.ApiProblem.Create(
            StatusCodes.Status400BadRequest,
            "INVALID_MODEL",
            "Invalid request",
            "The request body or parameters are invalid.",
            context.HttpContext.Request.Path);
        return new BadRequestObjectResult(problem);
    };
});
builder.Services.AddSingleton<MenuStore>();
builder.Services.AddScoped<AuditActionFilter>();
builder.Services.AddSingleton<IMenuService, MenuService>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddSingleton<FileEmailSender>(services =>
    new FileEmailSender(
        services.GetRequiredService<IHostEnvironment>().ContentRootPath));
builder.Services.AddSingleton<IEmailSender>(services =>
    new RetryingEmailSender(services.GetRequiredService<FileEmailSender>()));
builder.Services.AddSingleton(services =>
    new OrderConfirmedTemplateRenderer(
        services.GetRequiredService<IHostEnvironment>().ContentRootPath));
builder.Services.AddSingleton<OrderPlacedNotificationHandler>();
builder.Services.AddSingleton<OrderService>();
builder.Services.AddSingleton<IOrderService>(services =>
{
    var orderService = services.GetRequiredService<OrderService>();
    orderService.OrderPlaced +=
        services.GetRequiredService<OrderPlacedNotificationHandler>().HandleAsync;
    return orderService;
});
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddOptions<MenuOptions>()
    .Bind(builder.Configuration.GetSection("Menu"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var issuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Jwt:Issuer must be configured.");
var audience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Jwt:Audience must be configured.");
var signingKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) ||
    Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException(
        "Set Jwt:SigningKey to at least 32 bytes using user-secrets or an environment variable.");
}
var adminApiKey = builder.Configuration["Admin:ApiKey"];
if (string.IsNullOrWhiteSpace(adminApiKey) ||
    Encoding.UTF8.GetByteCount(adminApiKey) < 32)
{
    throw new InvalidOperationException(
        "Set Admin:ApiKey to at least 32 bytes using user-secrets or an environment variable.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";
                context.Response.Headers.WWWAuthenticate = "Bearer";
                await context.Response.WriteAsJsonAsync(ApiProblem.Create(
                    StatusCodes.Status401Unauthorized,
                    "UNAUTHENTICATED",
                    "Authentication required",
                    "Provide a valid bearer access token.",
                    context.Request.Path));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsJsonAsync(ApiProblem.Create(
                    StatusCodes.Status403Forbidden,
                    "FORBIDDEN",
                    "Access denied",
                    "The authenticated user cannot access this resource.",
                    context.Request.Path));
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddSingleton<IAuthorizationHandler, OrderOwnerHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderRestaurantHandler>();
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy("VerifiedRestaurant", policy =>
        policy.RequireRole(nameof(UserRole.Restaurant))
            .RequireClaim("restaurant_verified", "true"));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var retryAfterSeconds = context.Lease.TryGetMetadata(
            MetadataName.RetryAfter,
            out var retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : 60;
        context.HttpContext.Response.Headers["Retry-After"] =
            retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        context.HttpContext.Response.ContentType = "application/problem+json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            ApiProblem.Create(
                StatusCodes.Status429TooManyRequests,
                "RATE_LIMITED",
                "Too many requests",
                "Wait before retrying this operation.",
                context.HttpContext.Request.Path),
            cancellationToken);
    };
    options.AddPolicy("AuthEndpoints", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("Ordering", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>();
if (allowedOrigins is null ||
    allowedOrigins.Length == 0 ||
    allowedOrigins.Any(origin =>
        !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
        (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
        uri.UserInfo.Length != 0 ||
        uri.AbsolutePath != "/" ||
        uri.Query.Length != 0 ||
        uri.Fragment.Length != 0))
{
    throw new InvalidOperationException(
        "Configure Cors:AllowedOrigins with one or more explicit HTTP(S) origins.");
}

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AddisEats API",
        Description = "Restaurant discovery, menus, and order management for Addis Ababa.",
        Version = "v1"
    });

    options.SchemaFilter<OrderStatusSchemaFilter>();
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.Map("/admin", adminApp =>
{
    adminApp.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(ApiProblem.Create(
                StatusCodes.Status401Unauthorized,
                "UNAUTHENTICATED",
                "Access token is required",
                "Provide a valid bearer access token.",
                context.Request.Path));
            return;
        }

        if (!context.User.IsInRole(nameof(UserRole.Admin)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(ApiProblem.Create(
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "Admin role required",
                "The authenticated user does not have the Admin role.",
                context.Request.Path));
            return;
        }

        await next();
    });
    adminApp.UseMiddleware<ApiKeyMiddleware>();
    adminApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        await context.Response.WriteAsJsonAsync(new
        {
            branch = "admin",
            correlationId = context.TraceIdentifier
        });
    });
});

app.MapControllers();

app.Run();
