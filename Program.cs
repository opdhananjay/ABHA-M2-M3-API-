using Serilog;
using WEBABDMM2API.Extensions;
using WEBABDMM2API.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ── Serilog Structured Logging ───────────────────────────────────────────────
builder.Host.UseSerilog((context, loggerConfig) =>
{
    loggerConfig
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console(outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
        .WriteTo.File(
            path: "Logs/abdm-middleware-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] CorrelationId:{CorrelationId} {Message:lj}{NewLine}{Exception}",
            fileSizeLimitBytes: 50_000_000,
            rollOnFileSizeLimit: true);
});

// ── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

// ── Swagger/OpenAPI ──────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "ABDM Middleware API",
        Version = "v1",
        Description = "API for ABDM Gateway integration and callback handling",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "ABDM Support",
            Email = "support@abdm.example.com"
        }
    });

    // Include XML documentation comments
    var xmlFile = System.IO.Path.Combine(AppContext.BaseDirectory, "WEBABDMM2API.xml");
    if (System.IO.File.Exists(xmlFile))
    {
        options.IncludeXmlComments(xmlFile);
    }

    // Use fully qualified type names to prevent schema ID collisions
    options.CustomSchemaIds(type => type.FullName);
});

builder.Services.AddAbdmMiddlewareServices(builder.Configuration);

var app = builder.Build();

// ── Middleware Pipeline (order matters for security) ─────────────────────────
// 1. Correlation ID — first, so all downstream middleware can use it
app.UseMiddleware<CorrelationIdMiddleware>();

// 2. Swagger UI (before security headers so requests aren't blocked)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "swagger";  // Access at /swagger/index.html
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ABDM Middleware API v1");
    });
}

// 3. Security headers — OWASP/WASA compliance
app.UseMiddleware<SecurityHeadersMiddleware>();

// 4. Global exception handler — catches all unhandled exceptions
app.UseMiddleware<ExceptionHandlingMiddleware>();

// 5. Request/Response logging
app.UseMiddleware<RequestResponseLoggingMiddleware>();

// 6. HTTPS redirection
app.UseHttpsRedirection();

// 7. Authorization
app.UseAuthorization();

// 8. Map controllers
app.MapControllers();

Log.Information("ABDM Middleware API starting...");

app.Run();
