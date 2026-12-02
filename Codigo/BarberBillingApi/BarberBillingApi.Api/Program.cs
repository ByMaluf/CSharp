using System.Text.Json.Serialization;
using BarberBillingApi.Contracts;
using BarberBillingApi.Data;
using BarberBillingApi.Errors;
using BarberBillingApi.Reports;
using BarberBillingApi.Services;
using BarberBillingApi.Validation;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PdfSharp.Fonts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<BillingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Billing")
        ?? "Data Source=billing.db"));
builder.Services.AddScoped<IBillingRepository, BillingRepository>();
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IValidator<BillingRequest>, BillingValidator>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<ReportService>();

// Resolver configurado uma única vez, antes da primeira renderização PDF.
GlobalFontSettings.FontResolver = new LocalFontResolver(
    builder.Configuration["Reports:RegularFont"],
    builder.Configuration["Reports:BoldFont"]);

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<BillingDbContext>().Database.EnsureCreatedAsync();

// Apenas ambiente de desenvolvimento: não exponha Swagger sem revisão.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();
