

using HangfireBasicAuthenticationFilter;
using SurveyBasket.API.Settings;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServices(builder.Configuration);

builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration));

var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SurveyBasket API V1");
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

app.MapControllers();

app.Run();
