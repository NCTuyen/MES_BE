using Microsoft.EntityFrameworkCore;
using MesApi.Data;
using MesApi.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Database (use DbContext pooling + retry to reduce first-call overhead & improve resilience)
builder.Services.AddDbContextPool<MesDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("MesDb"),
        sql => sql.CommandTimeout(60)
                 .EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(2), errorNumbersToAdd: null)
    )
);

// ── Dependency Injection — Services ──────────────────────────────────────────
builder.Services.AddScoped<IWorkOrderService, WorkOrderService>();
builder.Services.AddScoped<IMaterialService, MaterialService>();
builder.Services.AddScoped<IProductionService, ProductionService>();
builder.Services.AddScoped<ITraceService, TraceService>();

// ── Controllers ───────────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        // camelCase JSON output
        opts.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
        // Avoid circular reference issues with EF navigation properties
        opts.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

// ── Health checks (useful for probe/warm-up)
builder.Services.AddHealthChecks();

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title       = "MES API — Work Order Tracking",
        Version     = "v1",
        Description = "Core MES module: Work Orders, Material Scan, Production Log, Traceability",
        Contact     = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "MES Dev Team"
        }
    });

    // Include XML doc comments (optional — works if GenerateDocumentationFile = true in .csproj)
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);
});

// ── CORS ──────────────────────────────────────────────────────────────────────
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)        // React:3000 / Vite:5173 / Vue:8080
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();                 // if you need cookies / auth headers
    });
});

// ── Build ─────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Middleware Pipeline ───────────────────────────────────────────────────────
// Enable Swagger UI (available in all environments).
// If you prefer to expose Swagger only in Development, move these back into the
// `if (app.Environment.IsDevelopment())` block.
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "MES API v1");
    c.RoutePrefix = "swagger";   // Swagger UI available at: /swagger
});

app.UseHttpsRedirection();
app.UseCors("FrontendPolicy");   // Must be BEFORE UseAuthorization
app.UseAuthorization();
app.MapControllers();

// Simple middleware to measure server processing time and return it in a response header
app.Use(async (context, next) =>
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    await next();
    sw.Stop();
    context.Response.Headers["X-Server-Duration-ms"] = sw.ElapsedMilliseconds.ToString();
});

// Health check endpoint (useful for warm-up probes)
app.MapHealthChecks("/health");

// ── Auto-migrate / seed in background after app start (avoid blocking first requests)
// Run migrations/seeding only in Development by default. This avoids long cold-start
// delay for the first HTTP requests while still allowing convenient local setup.
app.Lifetime.ApplicationStarted.Register(() =>
{
    _ = Task.Run(async () =>
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

            if (env.IsDevelopment())
            {
                var db = scope.ServiceProvider.GetRequiredService<MesDbContext>();
                // Perform migrations and seed in background
                db.Database.Migrate();
                await DataSeeder.SeedAsync(db);
                logger.LogInformation("Database migration and seeding completed in background.");
            }
            else
            {
                logger.LogInformation("Skipping automatic background migration/seed in non-development environment.");
            }
        }
        catch (Exception ex)
        {
            var logger = app.Services.GetRequiredService<ILogger<Program>>();
            logger.LogWarning(ex, "Background migration/seed failed or skipped.");
        }
    });
});

app.Run();
