using Lycoris.Quartz;
using Lycoris.Quartz.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using QuartzSample;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddQuartzSchedulerCenter(opt =>
{
    opt.EnableRunStandbyJobOnApplicationStart = true;
    opt.EnableHealthChecks = true;
    opt.EnableJobLogScope = true;
    opt.HealthCheckConfiguration = check =>
    {
        check.Tags.Add("ready");
        check.StaleFiringTolerance = 3;
    };
})
.AddQuartzSchedulerJob<TestJob>()
.AddQuartzSchedulerJob<TestJob2>()
.AddQuartzSchedulerJob<TestJob3>(opt =>
{
    opt.JobName = "测试任务3";
    opt.Trigger = QuartzTriggerEnum.SIMPLE;
    opt.IntervalSecond = 10;
    opt.Standby = true;
})
.AddQuartzSchedulerJob<TestJob4>()
.AddQuartzSchedulerJob<TestJob5>();

// 示例环境显式允许匿名；生产环境应配置认证/授权策略或删除 AllowAnonymous 配置。
builder.Services.AddQuartzSchedulerCenterWeb(opt =>
{
    opt.EnableHttpApi = true;
    opt.HttpApiAllowAnonymous = true;
    opt.EnableDashboard = true;
    opt.DashboardAllowAnonymous = true;
    opt.DashboardApplicationName = "QuartzSample";
});

var app = builder.Build();

app.MapQuartzSchedulerCenterWeb();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", async ([FromServices] IQuartzSchedulerCenter center) =>
{
    for (int i = 0; i < 10; i++)
    {
        await center.AddOnceJobAsync<TestJob3>($"测试启动参数-{i}");
    }

    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateTime.Now.AddDays(index),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
});

app.Run();

internal record WeatherForecast(DateTime Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
