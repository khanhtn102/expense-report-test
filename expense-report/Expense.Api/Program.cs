using Authorization;
using Authorization.APIs.Middleware;
using Carter;
using Expense.Api;
using Expense.Api.Authorization;
using Expense.Shared.Configuration;
using Expense.Shared.Messaging;
using Expense.Shared.Middleware;
using Expense.Shared.Options;
using ExpenseReport;

var builder = WebApplication.CreateBuilder(args);

var allowOrigins = "_allowOrigins";
builder.Services.AddCors(options =>
{
    options.AddPolicy(allowOrigins,
        builder => builder
        .AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader());
});

// Modules assembly
var authenAssembly = typeof(AuthorizationModule).Assembly;
var expenseReportAssembly = typeof(ExpenseReportModule).Assembly;

// Add APIs from modules (Using Carter)
builder.Services.AddCarterWithAssemblies(authenAssembly, expenseReportAssembly);

// Add MediatR for CQRS
builder.Services.AddMediatRWithAssemblies(authenAssembly, expenseReportAssembly);

// Add MassTransit
builder.Services.AddMassTransitWithAssemblies(builder.Configuration, authenAssembly, expenseReportAssembly);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add caching
builder.Services.AddMemoryCache();

// Add HttpContextAccessor for accessing HTTP context in services
builder.Services.AddHttpContextAccessor();

// Add custom authentication
builder.Services.AddCustomAuthentication(builder.Configuration);

// Add scope-based authorization policies
builder.Services.AddExpenseReportScopePolicies();

// Add module services
builder.Services.AddAuthorizationModule(builder.Configuration);
builder.Services.AddExpenseReportModule(builder.Configuration);

// Options
builder.Services.Configure<IdentityOption>(builder.Configuration.GetSection("Identity"));
builder.Services.Configure<SessionOption>(builder.Configuration.GetSection("Session"));
builder.Services.Configure<JwtOption>(builder.Configuration.GetSection("Jwt"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(allowOrigins);

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.MapCarter();

app.UseHttpsRedirection();

// Middleware order is important
app.UseAuthentication();
app.UseMiddleware<SessionValidationMiddleware>();
app.UseAuthorization();

app.MapControllers();

// Use modules
app.UseAuthorizationModule();
app.UseExpenseReportModule();

app.Run();

public partial class Program
{
}
