using System.Text;
using AddisEats.Api.AI;
using AddisEats.Api.Authorization;
using AddisEats.Api.Data;
using AddisEats.Api.Hubs;
using AddisEats.Api.Middleware;
using AddisEats.Api.Notifications;
using AddisEats.Api.Options;
using AddisEats.Api.Services;
using AddisEats.Api.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.Configure<MenuOptions>(builder.Configuration.GetSection(MenuOptions.SectionName));
builder.Services.AddOptions<MenuOptions>()
    .Bind(builder.Configuration.GetSection(MenuOptions.SectionName))
    .Validate(x => x.DefaultPageSize is > 0 and <= 100, "DefaultPageSize must be 1–100.")
    .Validate(x => x.MaximumPriceEtb > 0, "MaximumPriceEtb must be positive.")
    .ValidateOnStart();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));

var signingKey = builder.Configuration["Jwt:SigningKey"];
var signingKeyBytes = string.IsNullOrWhiteSpace(signingKey)
    ? System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)
    : Convert.FromBase64String(signingKey);
if (string.IsNullOrWhiteSpace(signingKey))
    builder.Configuration["Jwt:SigningKey"] = Convert.ToBase64String(signingKeyBytes);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("OrderRead", OrderOperations.Read);
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton<IAuthorizationHandler, OrderOwnerHandler>();

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("AddisEatsCors", policy =>
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddSingleton<AddisEatsStore>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddSingleton<NotificationQueue>();
builder.Services.AddSingleton<IEmailSender, FileEmailSender>();
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddSingleton<IAiClient, FakeAiClient>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Addis Eats API",
        Version = "v1",
        Description = "Menu, restaurant, order, authentication and delivery API"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
});

builder.Services.AddHealthChecks();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseExceptionMiddleware();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AddisEatsCors");
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live").AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapControllers();
app.MapHub<OrderHub>("/hubs/orders");

app.Map("/admin", branch =>
{
    branch.Use(async (context, next) =>
    {
        var expected = app.Configuration["Admin:ApiKey"];
        if (string.IsNullOrEmpty(expected) || context.Request.Headers["X-Api-Key"] != expected)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { code = "API_KEY_REQUIRED", message = "A valid API key is required." });
            return;
        }
        await next();
    });
    branch.Run(context => context.Response.WriteAsJsonAsync(new { status = "Admin branch authorized" }));
});

app.Run();
