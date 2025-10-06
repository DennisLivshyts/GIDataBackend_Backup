using Microsoft.EntityFrameworkCore;
using GIDataBackend.Data;
using GIDataBackend.Services;
using GIDataBackend.Configuration;
// Temporarily comment out JWT imports
// using Microsoft.AspNetCore.Authentication.JwtBearer;
// using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Collections.Generic;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Configure Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Set minimum log level for debugging LDAP issues
if (builder.Environment.IsDevelopment())
{
    builder.Logging.SetMinimumLevel(LogLevel.Debug);
}

// Add services to the container.
builder.Services.AddControllers().AddJsonOptions(opts =>
{
    // Avoid cycles when returning entities with bi-directional navigation properties
    opts.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

// Configure MediaSettings from appsettings.json
builder.Services.Configure<MediaSettings>(
    builder.Configuration.GetSection("MediaSettings"));

// Add Entity Framework
builder.Services.AddDbContext<GIDataContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register custom services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IGIDataService, GIDataService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IGroupService, GroupService>();

// TEMPORARILY COMMENTED OUT - JWT Configuration
/*
var jwtKey = builder.Configuration["Jwt:Key"] ?? builder.Configuration["Jwt:SecretKey"];
if (!string.IsNullOrEmpty(jwtKey))
{
    var keyBytes = Encoding.UTF8.GetBytes(jwtKey);
    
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
                IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                ClockSkew = TimeSpan.FromMinutes(5)
            };
        });
}
else
{
    throw new InvalidOperationException("JWT key is not configured. Please set Jwt:SecretKey in appsettings.json");
}

// Add authorization policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("IsAdmin", policy =>
    {
        policy.RequireClaim("isAdmin", "true");
    });
});
*/

// Add CORS for React frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", corsBuilder =>
    {
        // Production origins
        var origins = new List<string>
        {
            "https://gidata.ucsfmedicalcenter.org",
            "https://gidata.ucsfmedicalcenter.org:443",
            "https://GIData.ucsfmedicalcenter.org",
            "https://GIData.ucsfmedicalcenter.org:443"
        };

        // Add common local dev origins when running in Development
        if (builder.Environment.IsDevelopment())
        {
            origins.AddRange(new[] {
                "http://localhost:3000",
                "http://localhost:3001", 
                "http://localhost:5173",
                "http://localhost:8080",
                "http://localhost:5245",
                "http://localhost:14819",
                "https://localhost:7051",
                "https://localhost:7000",
                "https://localhost:44323"
            });
        }

        corsBuilder
            .WithOrigins(origins.ToArray())
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// Add API Explorer and Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Global exception handling middleware
app.UseExceptionHandler(appError =>
{
    appError.Run(async context =>
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        var exceptionFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        
        if (exceptionFeature != null)
        {
            logger.LogError(exceptionFeature.Error, "Unhandled exception occurred");
            
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            
            var response = new
            {
                message = app.Environment.IsDevelopment() 
                    ? exceptionFeature.Error.Message 
                    : "An error occurred processing your request",
                details = app.Environment.IsDevelopment() 
                    ? exceptionFeature.Error.StackTrace 
                    : null
            };
            
            await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
        }
    });
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // Use HSTS in production
    app.UseHsts();
}

app.UseHttpsRedirection();

// Enable CORS (must be before authentication/authorization)
app.UseCors("AllowReactApp");

// TEMPORARILY COMMENTED OUT - Authentication middleware
// app.UseAuthentication();
// app.UseAuthorization();

// Log startup information
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Application starting up");
logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);
// Temporarily comment out JWT logging
// logger.LogInformation("JWT Issuer: {Issuer}", builder.Configuration["Jwt:Issuer"]);
// logger.LogInformation("JWT Audience: {Audience}", builder.Configuration["Jwt:Audience"]);

// Test database connection on startup
try
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<GIDataContext>();
    await dbContext.Database.CanConnectAsync();
    logger.LogInformation("Database connection successful");
}
catch (Exception ex)
{
    logger.LogError(ex, "Database connection failed");
}

// Map controllers
app.MapControllers();

// Add a simple health check endpoint
app.MapGet("/health", () => new { status = "healthy", timestamp = DateTime.UtcNow });

app.Run();