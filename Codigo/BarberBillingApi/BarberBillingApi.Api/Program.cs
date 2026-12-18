using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using BarberBillingApi.Domain;
using BarberBillingApi.Errors;
using BarberBillingApi.Reports;
using BarberBillingApi.Security;
using BarberBillingApi.Services;
using BarberBillingApi.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PdfSharp.Fonts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Barbearia • Usuários e faturamentos", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Cole apenas o accessToken obtido em POST /api/auth/login."
    });
    options.OperationFilter<SwaggerSecurity>();
    options.SchemaFilter<UserRequestSchema>();
});
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<BillingDbContext>((services, options) =>
{
    var connection = services.GetRequiredService<IConfiguration>().GetConnectionString("Billing");
    var sqlite = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connection ?? "Data Source=billing.db")
    {
        ForeignKeys = true
    };
    options.UseSqlite(sqlite.ToString());
});
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<IValidator<RegisterUserRequest>, RegisterUserValidator>();
builder.Services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserValidator>();
builder.Services.AddScoped<IValidator<LoginRequest>, LoginValidator>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<Passwords>();

var key = JwtTokens.ReadKey(builder.Configuration["Jwt:Key"], builder.Environment.IsDevelopment());
builder.Services.AddSingleton(key);
builder.Services.AddSingleton<JwtTokens>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => JwtTokens.Configure(options, key));
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("credentials", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddScoped<IBillingRepository, BillingRepository>();
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IValidator<BillingRequest>, BillingValidator>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<ReportService>();

// Resolver configurado uma única vez, antes da primeira renderização PDF.
GlobalFontSettings.FontResolver ??= new LocalFontResolver(
    builder.Configuration["Reports:RegularFont"],
    builder.Configuration["Reports:BoldFont"]);

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<BillingDbContext>().Database.MigrateAsync();

// Apenas ambiente de desenvolvimento: não exponha Swagger sem revisão.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
// Todas as ações exigem autenticação, exceto as marcadas com [AllowAnonymous].
app.MapControllers().RequireAuthorization();
app.Run();

public partial class Program { }
