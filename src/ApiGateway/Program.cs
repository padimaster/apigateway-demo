using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Load Ocelot configuration
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// Add Ocelot services
builder.Services.AddOcelot();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors("AllowAll");

// Middleware to handle health endpoint and add gateway secret header
// Must be before Ocelot to intercept requests
var gatewaySecret = builder.Configuration["GatewaySecret"] ?? "default-gateway-secret-change-in-production";
app.Use(async (context, next) =>
{
    // Health endpoint - respond directly before Ocelot processes it
    if (context.Request.Path.StartsWithSegments("/health"))
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("{\"status\":\"healthy\"}");
        return;
    }

    // Add gateway secret header to all other requests
    context.Request.Headers["X-Gateway-Secret"] = gatewaySecret;
    await next();
});

await app.UseOcelot();

app.Run();
