using ApiEmployee.Data;
using ApiEmployee.Mappings;
using ApiEmployee.Middleware;
using ApiEmployee.Models.DTOs;
using ApiEmployee.Repositories;
using ApiEmployee.Services;
using ApiEmployee.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add DbContext with PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Repository
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

// Add Service
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

// Add AutoMapper
builder.Services.AddAutoMapper(typeof(EmployeeMappingProfile));

// Add Validators
builder.Services.AddScoped<IValidator<EmployeeCreateDto>, EmployeeCreateDtoValidator>();
builder.Services.AddScoped<IValidator<EmployeeUpdateDto>, EmployeeUpdateDtoValidator>();

// Add Controllers
builder.Services.AddControllers();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowApiGateway", policy =>
    {
        policy.WithOrigins("http://localhost:5000", "http://apigateway:5000", "http://apigateway:5050")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add HttpClient for gateway health checks
builder.Services.AddHttpClient("GatewayHealthCheck", client =>
{
    client.Timeout = TimeSpan.FromMilliseconds(
        builder.Configuration.GetValue<int>("GatewayAccess:HealthCheckTimeoutMs", 2000));
});

// Add Gateway Health Checker as singleton (background service)
builder.Services.AddSingleton<GatewayHealthChecker>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<GatewayHealthChecker>());

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowApiGateway");

// Health endpoint for this service (excluded from gateway-aware middleware)
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

// Gateway-aware access control middleware
app.UseGatewayAwareAccess();

app.MapControllers();

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.Run();
