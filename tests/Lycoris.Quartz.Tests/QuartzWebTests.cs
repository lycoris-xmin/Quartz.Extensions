using System.Net;
using Lycoris.Quartz;
using Lycoris.Quartz.AspNetCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace Lycoris.Quartz.Tests;

public sealed class QuartzWebTests
{
    [Fact]
    public async Task WebOperations_ExposeEndpointsWhenAnonymousIsExplicitlyAllowed()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddQuartzSchedulerCenter(options => options.EnableHealthChecks = true);
        builder.Services.AddQuartzSchedulerCenterWeb(options =>
        {
            options.EnableHttpApi = true;
            options.HttpApiAllowAnonymous = true;
            options.EnableDashboard = true;
            options.DashboardAllowAnonymous = true;
            options.HealthCheckPath = "/health/quartz";
            options.MapDashboardStaticAssets = false;
        });

        await using var app = builder.Build();
        app.MapQuartzSchedulerCenterWeb();

        try
        {
            await app.StartAsync();
            var center = app.Services.GetRequiredService<IQuartzSchedulerCenter>();
            await center.StartScheduleAsync();

            using var client = app.GetTestClient();

            var health = await client.GetAsync("/health/quartz");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            Assert.Equal("Healthy", await health.Content.ReadAsStringAsync());

            var schedulers = await client.GetAsync("/quartz-api/schedulers");
            Assert.Equal(HttpStatusCode.OK, schedulers.StatusCode);
            Assert.Contains("QuartzScheduler", await schedulers.Content.ReadAsStringAsync());

            var dashboard = await client.GetAsync("/quartz");
            Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
            Assert.Contains("Quartz", await dashboard.Content.ReadAsStringAsync());
        }
        finally
        {
            var scheduler = app.Services.GetRequiredService<IScheduler>();
            if (scheduler.Status is not (SchedulerStatus.Shutdown or SchedulerStatus.Unknown))
                await scheduler.Shutdown(waitForJobsToComplete: true);

            await app.StopAsync();
        }
    }

    [Fact]
    public async Task HttpApi_HonorsConfiguredAuthorizationPolicy()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddQuartzSchedulerCenter();
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("DenyAll", policy => policy.RequireAssertion(_ => false));
        builder.Services.AddQuartzSchedulerCenterWeb(options =>
        {
            options.EnableHttpApi = true;
            options.HttpApiAuthorizationPolicy = "DenyAll";
        });

        await using var app = builder.Build();
        app.MapQuartzSchedulerCenterWeb();

        await app.StartAsync();
        using var client = app.GetTestClient();
        var response = await client.GetAsync("/quartz-api/schedulers");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HttpApi_RefusesToStartWithoutAuthorizationOrAnonymous()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddQuartzSchedulerCenter();
        builder.Services.AddQuartzSchedulerCenterWeb(options => options.EnableHttpApi = true);

        await using var app = builder.Build();
        app.MapQuartzSchedulerCenterWeb();

        var exception = await Assert.ThrowsAnyAsync<Exception>(() => app.StartAsync());
        Assert.Contains("authorization", exception.ToString(), StringComparison.OrdinalIgnoreCase);
    }
}
