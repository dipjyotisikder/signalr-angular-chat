using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SignalR.Api.Configuration;
using SignalR.Api.Constants;
using SignalR.Api.Data.SqLite;
using SignalR.Api.Hubs;
using SignalR.Api.Infrastructure.DependencyInjection;
using SignalR.Api.MessagingModule.Services;
using SignalR.Api.UserModule.Services;

// SERVICE CONTAINER
var builder = WebApplication.CreateBuilder(args);

var appConfiguration = builder.Configuration.GetSection("AppConfiguration").Get<AppConfiguration>() ?? new AppConfiguration();
builder.Services.AddSingleton(appConfiguration);

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (jwtOptions.SecretKey.Length < 32)
{
    throw new InvalidOperationException("Set Jwt:SecretKey to a secret of at least 32 characters.");
}

builder.Services.AddSingleton(jwtOptions);

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors();
builder.Services.AddHealthChecks();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
            ClockSkew = TimeSpan.Zero,
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // WebSockets send the token in the query string. Read it for the hub only.
                var accessToken = context.Request.Query["access_token"];
                var isHubRequest = context.HttpContext.Request.Path
                    .StartsWithSegments(HubConstants.HUB_ENDPOINT);
                if (!string.IsNullOrEmpty(accessToken) && isHubRequest)
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddSqLiteDatabase(builder.Configuration);

builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IConversationService, ConversationService>();
builder.Services.AddScoped<IMessageService, MessageService>();

builder.Services.AddInfrastructureDependencies(builder.Configuration);

// PIPELINE
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(corsBuilder => corsBuilder
    .WithOrigins(appConfiguration.AllowedOrigins)
    .AllowAnyMethod()
    .AllowAnyHeader()
    .AllowCredentials());

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ApplicationHub>(HubConstants.HUB_ENDPOINT);
app.MapHealthChecks("/health");

// Create or update the database before the first request.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<SqLiteDataContext>();
    dbContext.Database.Migrate();
}

app.Run();

/// <summary>
/// The entry point, public so the integration tests can start the app.
/// </summary>
public partial class Program;
