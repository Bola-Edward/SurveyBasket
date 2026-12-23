
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServices(builder.Configuration);

builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration));

var app = builder.Build();

await DatabaseSeeder.SeedAsync(app.Services, app.Configuration);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi().WithDocumentPerVersion();
    app.MapScalarApiReference(options =>
    {
        options.AddDocument("v1", "SurveyBasket API V1")
               .AddDocument("v2", "SurveyBasket API V2");
    });
}

var hangfireSettings = app.Services.GetRequiredService<IOptions<HangfireSettings>>().Value;

app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization =
    [
        new HangfireCustomBasicAuthenticationFilter
        {
            User = hangfireSettings.Username,
            Pass = hangfireSettings.Password
        }
    ]
});

RecurringJob.AddOrUpdate<INotificationService>(
    recurringJobId: "SendNewPollsNotification",
    methodCall: service => service.SendNewPollsNotification(null),
    cronExpression: Cron.Daily
);

app.UseCors();

app.UseAuthorization();

app.UseExceptionHandler();

app.UseRateLimiter();

app.MapControllers();

// All Health Checks
var healthEndpoint = app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

if (!app.Environment.IsDevelopment())
{
    healthEndpoint.RequireAuthorization(policy => policy.RequireRole(DefaultRoles.AdminRoleName));
}

// Liveness
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// Readiness
var readinessOptions = new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
};

if (app.Environment.IsDevelopment())
{
    readinessOptions.ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse;
}

app.MapHealthChecks("/health/ready", readinessOptions);

app.Run();