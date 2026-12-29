using System.Diagnostics;
using Lycoris.Quartz;
using Lycoris.Quartz.Constant;
using Lycoris.Quartz.Listener;
using Lycoris.Quartz.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Quartz;

namespace Lycoris.Quartz.Tests;

public sealed class QuartzUpgradeTests
{
    [Fact]
    public async Task BaseJob_UsesQuartzDependencyInjectionScope_AndOnceJobIsRemoved()
    {
        var state = new OnceJobState();

        await using var host = await SchedulerHost.CreateAsync(services =>
        {
            services.AddSingleton(state);
            services.AddScoped<ScopedMarker>();
            services.AddQuartzSchedulerJob<ScopedOnceJob>();
        });

        await host.StartAsync();

        await host.Center.AddOnceJobAsync<ScopedOnceJob>();
        await WaitUntilAsync(() => Volatile.Read(ref state.Executed) == 1, "the once job did not execute");

        var jobKey = new JobKey("scoped-once-job", QuartzConstant.JOB_DEFAULT_GROUP);
        await WaitUntilAsync(
            () => !host.Scheduler.Exists(jobKey).AsTask().GetAwaiter().GetResult(),
            "the once job was not removed");

        Assert.Equal(1, Volatile.Read(ref state.Executed));
        Assert.NotEqual(Guid.Empty, state.MarkerId);
        Assert.Equal("scoped-once-job", state.JobName);
        Assert.Equal(typeof(ScopedOnceJob), state.InstanceType);
        Assert.True(state.PersistJobDataAfterExecution);
        Assert.True(state.DisallowConcurrentExecution);
        Assert.False(string.IsNullOrEmpty(state.TraceId));
    }

    [Fact]
    public async Task BaseJob_DataHelpers_RoundTripArgsAndPersistableValues()
    {
        var state = new DataOnceJobState();

        await using var host = await SchedulerHost.CreateAsync(services =>
        {
            services.AddSingleton(state);
            services.AddQuartzSchedulerJob<DataOnceJob>();
        });

        await host.StartAsync();

        await host.Center.AddOnceJobAsync<DataOnceJob, DataOncePayload>(new DataOncePayload
        {
            Name = "demo",
            Count = 7
        });

        await WaitUntilAsync(() => Volatile.Read(ref state.Executed) == 1, "the data job did not execute");

        Assert.Equal("demo", state.Args?.Name);
        Assert.Equal(7, state.Args?.Count);
        Assert.True(state.ComplexStoredAsString);
        Assert.Equal("demo", state.Complex?.Name);
        Assert.Equal(7, state.Complex?.Count);
        Assert.Equal(42, state.IntValue);
        Assert.Equal("fallback", state.MissingValue);
        Assert.True(state.ExceptionStoredAsString);
        Assert.Equal("boom", state.ExceptionMessage);
    }

    [Fact]
    public async Task SchedulerCenter_ManagesJobsInCustomGroups()
    {
        var state = new ManualLifecycleState();

        await using var host = await SchedulerHost.CreateAsync(services =>
        {
            services.AddSingleton(state);
            services.AddQuartzSchedulerJob<ManualLifecycleJob>();
        });

        await host.StartAsync();

        await host.Center.AddJobAsync<ManualLifecycleJob>(new QuartzSchedulerOption
        {
            JobName = "manual-job",
            JobGroup = "custom-group",
            Trigger = QuartzTriggerEnum.SIMPLE,
            IntervalSecond = 60,
            RunTimes = 3,
            BeginTime = DateTimeOffset.Now.AddHours(1),
            Remark = "manual lifecycle test",
            DisallowConcurrentExecution = true
        });

        var detail = await host.Center.GetJobDetailsAsync("manual-job", "custom-group");
        Assert.NotNull(detail);
        Assert.Equal("manual-job", detail.JobName);
        Assert.Equal("custom-group", detail.JobGroup);
        Assert.Equal(QuartzTriggerEnum.SIMPLE, detail.TriggerType);
        Assert.Equal(TriggerState.Normal, detail.Status);
        Assert.Equal(60, detail.IntervalSeconds);
        Assert.Equal(3, detail.RunTimes);
        Assert.Equal("manual lifecycle test", detail.JobDescription);

        await host.Center.RunJobAsync("manual-job", "custom-group");
        await WaitUntilAsync(() => Volatile.Read(ref state.Executed) == 1, "the manual job did not execute");

        var executedDetail = await host.Center.GetJobDetailsAsync("manual-job", "custom-group");
        Assert.NotNull(executedDetail);
        Assert.Equal(1, executedDetail.RunCount);

        await host.Center.StopJobAsync("manual-job", "custom-group");
        Assert.Equal(TriggerState.Paused, (await host.Center.GetJobDetailsAsync("manual-job", "custom-group"))!.Status);

        await host.Center.StartJobAsync("manual-job", "custom-group");
        Assert.Equal(TriggerState.Normal, (await host.Center.GetJobDetailsAsync("manual-job", "custom-group"))!.Status);

        await host.Center.RemoveJobAsync("manual-job", "custom-group");
        Assert.Null(await host.Center.GetJobDetailsAsync("manual-job", "custom-group"));
    }

    [Fact]
    public async Task CronJob_DetailsExposeCronExpressionAndMisfireInstruction()
    {
        await using var host = await SchedulerHost.CreateAsync(services =>
        {
            services.AddQuartzSchedulerJob<CronManualJob>();
        });

        await host.StartAsync();
        await host.Center.AddJobAsync<CronManualJob>();

        var detail = await host.Center.GetJobDetailsAsync("cron-job", QuartzConstant.JOB_DEFAULT_GROUP);
        Assert.NotNull(detail);
        Assert.Equal(QuartzTriggerEnum.CRON, detail.TriggerType);
        Assert.Equal("0 0 8 * * ?", detail.Cron);
        Assert.Equal(TriggerState.Normal, detail.Status);

        var trigger = Assert.Single(await host.Scheduler.GetTriggersOfJob(new JobKey("cron-job", QuartzConstant.JOB_DEFAULT_GROUP)));
        var cronTrigger = Assert.IsAssignableFrom<ICronTrigger>(trigger);
        Assert.Equal(CronTriggerMisfireInstruction.DoNothing, cronTrigger.MisfireInstruction);
    }

    [Fact]
    public async Task RecurrenceAndUnixCronJobs_AreScheduledWithQuartz4Triggers()
    {
        await using var host = await SchedulerHost.CreateAsync(services =>
        {
            services.AddQuartzSchedulerJob<RecurrenceManualJob>();
            services.AddQuartzSchedulerJob<UnixCronManualJob>();
        });

        await host.StartAsync();
        await host.Center.AddJobAsync<RecurrenceManualJob>();
        await host.Center.AddJobAsync<UnixCronManualJob>();

        var recurrence = await host.Center.GetJobDetailsAsync("recurrence-job", QuartzConstant.JOB_DEFAULT_GROUP);
        Assert.NotNull(recurrence);
        Assert.Equal(QuartzTriggerEnum.RECURRENCE, recurrence.TriggerType);
        Assert.Equal("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO", recurrence.RecurrenceRule);
        Assert.Equal(TriggerState.Normal, recurrence.Status);

        var recurrenceTrigger = Assert.Single(await host.Scheduler.GetTriggersOfJob(
            new JobKey("recurrence-job", QuartzConstant.JOB_DEFAULT_GROUP)));
        var rruleTrigger = Assert.IsAssignableFrom<IRecurrenceTrigger>(recurrenceTrigger);
        Assert.Equal("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO", rruleTrigger.RecurrenceRule);
        Assert.Equal(RecurrenceTriggerMisfireInstruction.DoNothing, rruleTrigger.MisfireInstruction);
        Assert.Equal("Asia/Shanghai", rruleTrigger.TimeZone.Id);

        var unixCron = await host.Center.GetJobDetailsAsync("unix-cron-job", QuartzConstant.JOB_DEFAULT_GROUP);
        Assert.NotNull(unixCron);
        Assert.Equal(QuartzTriggerEnum.CRON, unixCron.TriggerType);
        Assert.Equal("0 0 4 ? * MON", unixCron.Cron);

        var cronTrigger = Assert.Single(await host.Scheduler.GetTriggersOfJob(
            new JobKey("unix-cron-job", QuartzConstant.JOB_DEFAULT_GROUP)));
        var unixTrigger = Assert.IsAssignableFrom<ICronTrigger>(cronTrigger);
        Assert.Equal("0 0 4 ? * MON", unixTrigger.CronExpressionString);
        Assert.Equal("UTC", unixTrigger.TimeZone.Id);
        Assert.NotNull(unixTrigger.NextFireTimeUtc);
    }

    [Fact]
    public async Task QueryApis_ReturnPagedResultsWithTotals()
    {
        await using var host = await SchedulerHost.CreateAsync(services =>
        {
            services.AddQuartzSchedulerJob<ManualLifecycleJob>();
        });

        await host.StartAsync();
        for (var i = 0; i < 3; i++)
        {
            await host.Center.AddJobAsync<ManualLifecycleJob>(new QuartzSchedulerOption
            {
                JobName = $"query-job-{i}",
                JobGroup = "query-group",
                Trigger = QuartzTriggerEnum.SIMPLE,
                IntervalSecond = 60,
                BeginTime = DateTimeOffset.Now.AddHours(1)
            });
        }

        var jobs = await host.Center.QueryJobsAsync(new JobQuery
        {
            Group = GroupMatcher<JobKey>.GroupEquals("query-group"),
            Take = 2,
            IncludeTotalCount = true
        });

        Assert.Equal(2, jobs.Items.Count);
        Assert.Equal(3, jobs.TotalCount);
        Assert.True(jobs.HasMore);

        var nextJobs = await host.Center.QueryJobsAsync(new JobQuery
        {
            Group = GroupMatcher<JobKey>.GroupEquals("query-group"),
            Skip = 2,
            Take = 2,
            IncludeTotalCount = true
        });
        Assert.Single(nextJobs.Items);
        Assert.False(nextJobs.HasMore);

        var triggers = await host.Center.QueryTriggersAsync(new TriggerQuery
        {
            Group = GroupMatcher<TriggerKey>.GroupEquals("query-group"),
            Take = 2,
            IncludeTotalCount = true
        });
        Assert.Equal(2, triggers.Items.Count);
        Assert.Equal(3, triggers.TotalCount);
        Assert.True(triggers.HasMore);
        Assert.All(triggers.Items, item => Assert.Equal("query-group", item.Key.Group));
    }

    [Fact]
    public async Task TriggerState_ReportsExecutingAndRunningFireInstances()
    {
        var state = new BlockingJobState();

        await using var host = await SchedulerHost.CreateAsync(services =>
        {
            services.AddSingleton(state);
            services.AddQuartzSchedulerJob<BlockingJob>();
        });

        await host.StartAsync();
        await host.Center.AddJobAsync<BlockingJob>(new QuartzSchedulerOption
        {
            JobName = "blocking-job",
            JobGroup = "running-group",
            Trigger = QuartzTriggerEnum.SIMPLE,
            IntervalSecond = 60,
            BeginTime = DateTimeOffset.Now.AddSeconds(1)
        });

        try
        {
            await state.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Equal(TriggerState.Executing, await host.Center.GetTriggerStateAsync("blocking-job", "running-group"));

            var running = await host.Center.QueryFireInstancesAsync(new FireInstanceQuery
            {
                Job = new JobKey("blocking-job", "running-group")
            });
            Assert.Contains(running.Items, x => x.JobKey == new JobKey("blocking-job", "running-group"));
        }
        finally
        {
            state.Release.TrySetResult();
        }

        await WaitUntilAsync(
            () => host.Center.GetTriggerStateAsync("blocking-job", "running-group").GetAwaiter().GetResult() != TriggerState.Executing,
            "the blocking job did not finish");
    }

    [Fact]
    public async Task HealthChecks_ReportSchedulerReadiness()
    {
        var services = new ServiceCollection();
        services.AddQuartzSchedulerCenter(options =>
        {
            options.EnableHealthChecks = true;
            options.HealthCheckConfiguration = check => check.Tags.Add("ready");
        });

        await using var provider = services.BuildServiceProvider();
        var healthChecks = provider.GetRequiredService<HealthCheckService>();
        var center = provider.GetRequiredService<IQuartzSchedulerCenter>();
        var scheduler = provider.GetRequiredService<IScheduler>();

        var before = await healthChecks.CheckHealthAsync(registration => registration.Tags.Contains("quartz"));
        Assert.Equal(HealthStatus.Unhealthy, before.Status);
        Assert.Contains(before.Entries, entry => entry.Value.Tags.Contains("ready"));

        await center.StartScheduleAsync();
        var after = await healthChecks.CheckHealthAsync(registration => registration.Tags.Contains("quartz"));
        Assert.Equal(HealthStatus.Healthy, after.Status);

        await center.StopScheduleAsync();
        var standby = await healthChecks.CheckHealthAsync(registration => registration.Tags.Contains("quartz"));
        Assert.Equal(HealthStatus.Degraded, standby.Status);

        await scheduler.Shutdown(waitForJobsToComplete: true);
    }

    [Fact]
    public async Task CustomListeners_AreRegisteredWithQuartz4AndInvoked()
    {
        var state = new ListenerState();

        await using var host = await SchedulerHost.CreateAsync(
            services =>
            {
                services.AddSingleton(state);
                services.AddQuartzSchedulerJob<ListenerOnceJob>();
            },
            options =>
            {
                options.AddJobListener<FirstTestJobListener>()
                       .AddJobListener<SecondTestJobListener>()
                       .AddTriggerListener<TestTriggerListener>()
                       .AddSchedulerListener<TestSchedulerListener>();
            });

        await host.StartAsync();
        await host.Center.AddOnceJobAsync<ListenerOnceJob>();

        await WaitUntilAsync(
            () => Volatile.Read(ref state.JobToBeExecuted) >= 2
                  && Volatile.Read(ref state.JobWasExecuted) >= 2
                  && Volatile.Read(ref state.TriggerFired) >= 1
                  && Volatile.Read(ref state.SchedulerStarted) >= 1
                  && Volatile.Read(ref state.JobScheduled) >= 1,
            "custom listeners were not invoked");

        Assert.Equal(1, Volatile.Read(ref state.JobExecuted));
    }

    [Fact]
    public async Task StartAndStopSchedule_PreserveStandbyCycle()
    {
        await using var host = await SchedulerHost.CreateAsync();

        Assert.Equal(SchedulerStatus.Created, host.Scheduler.Status);
        Assert.False(await host.Center.StartScheduleAsync());
        Assert.Equal(SchedulerStatus.Running, host.Scheduler.Status);

        Assert.False(await host.Center.StopScheduleAsync());
        Assert.Equal(SchedulerStatus.Standby, host.Scheduler.Status);

        Assert.False(await host.Center.StartScheduleAsync());
        Assert.Equal(SchedulerStatus.Running, host.Scheduler.Status);
    }

    [Fact]
    public async Task Configuration_AcceptsQuartz4FlatProperties()
    {
        await using var host = await SchedulerHost.CreateAsync(
            configureBuilder: options =>
            {
                options.InstanceName = "CustomScheduler";
                options.ThreadCount = 4;
                options.Properties["quartz.serializer.type"] = "stj";
                options.Properties["quartz.jobStore.misfireThreshold"] = "30000";
            });

        Assert.Equal("CustomScheduler", host.Scheduler.SchedulerName);

        await host.Center.StartScheduleAsync();
        Assert.Equal(SchedulerStatus.Running, host.Scheduler.Status);
    }

    [Fact]
    public async Task HostedService_StartsSchedulerAndNonStandbyJobs()
    {
        var state = new AutoStartState();
        var services = new ServiceCollection();
        services.AddSingleton(state);
        services.AddQuartzSchedulerCenter(options => options.EnableRunStandbyJobOnApplicationStart = true);
        services.AddQuartzSchedulerJob<AutoStartJob>();

        await using var provider = services.BuildServiceProvider();
        var hostedService = Assert.Single(provider.GetServices<IHostedService>().OfType<DefaultQuartzJobHostedService>());
        var scheduler = provider.GetRequiredService<IScheduler>();

        await hostedService.StartAsync(CancellationToken.None);
        await WaitUntilAsync(() => Volatile.Read(ref state.Executed) >= 1, "the hosted job did not execute");
        Assert.Equal(SchedulerStatus.Running, scheduler.Status);

        await hostedService.StopAsync(CancellationToken.None);
        Assert.Equal(SchedulerStatus.Standby, scheduler.Status);

        await scheduler.Shutdown(waitForJobsToComplete: true);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, string failureMessage, int timeoutMs = 5000)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < timeoutMs)
        {
            if (condition())
                return;

            await Task.Delay(25);
        }

        Assert.Fail($"{failureMessage} (timeout: {timeoutMs} ms)");
    }

    private sealed class SchedulerHost : IAsyncDisposable
    {
        private SchedulerHost(ServiceProvider provider, IQuartzSchedulerCenter center, IScheduler scheduler)
        {
            Provider = provider;
            Center = center;
            Scheduler = scheduler;
        }

        public ServiceProvider Provider { get; }
        public IQuartzSchedulerCenter Center { get; }
        public IScheduler Scheduler { get; }

        public static Task<SchedulerHost> CreateAsync(
            Action<IServiceCollection>? configureServices = null,
            Action<QuartzBuilder>? configureBuilder = null)
        {
            var services = new ServiceCollection();
            services.AddQuartzSchedulerCenter(options =>
            {
                options.EnableRunStandbyJobOnApplicationStart = false;
                configureBuilder?.Invoke(options);
            });
            configureServices?.Invoke(services);

            var provider = services.BuildServiceProvider();
            return Task.FromResult(new SchedulerHost(
                provider,
                provider.GetRequiredService<IQuartzSchedulerCenter>(),
                provider.GetRequiredService<IScheduler>()));
        }

        public async Task StartAsync()
        {
            await Center.StartScheduleAsync();
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (Scheduler.Status is not (SchedulerStatus.Shutdown or SchedulerStatus.Unknown))
                    await Scheduler.Shutdown(waitForJobsToComplete: true);
            }
            catch (SchedulerException)
            {
                // The DI container also owns the scheduler lifetime.
            }

            await Provider.DisposeAsync();
        }
    }
}

public sealed class ScopedMarker
{
    public Guid Id { get; } = Guid.NewGuid();
}

public sealed class OnceJobState
{
    public int Executed;
    public Guid MarkerId { get; set; }
    public string? JobName { get; set; }
    public string? TraceId { get; set; }
    public Type? InstanceType { get; set; }
    public bool PersistJobDataAfterExecution { get; set; }
    public bool DisallowConcurrentExecution { get; set; }
}

[QuartzJob("scoped-once-job", Trigger = QuartzTriggerEnum.SIMPLE, IntervalSecond = 1, Standby = true)]
public sealed class ScopedOnceJob : BaseQuartzJob
{
    private readonly OnceJobState _state;
    private readonly ScopedMarker _marker;

    public ScopedOnceJob(OnceJobState state, ScopedMarker marker)
    {
        _state = state;
        _marker = marker;
    }

    protected override Task DoWorkAsync()
    {
        _state.MarkerId = _marker.Id;
        _state.JobName = JobName;
        _state.TraceId = JobTraceId;
        _state.InstanceType = Context.JobInstance.GetType();
        _state.PersistJobDataAfterExecution = Context.JobDetail.PersistJobDataAfterExecution;
        _state.DisallowConcurrentExecution = Context.JobDetail.ConcurrentExecutionDisallowed;
        Interlocked.Increment(ref _state.Executed);
        return Task.CompletedTask;
    }
}

public sealed class DataOncePayload
{
    public string? Name { get; set; }
    public int Count { get; set; }
}

public sealed class DataOnceComplexPayload
{
    public string? Name { get; set; }
    public int Count { get; set; }
}

public sealed class DataOnceJobState
{
    public int Executed;
    public DataOncePayload? Args { get; set; }
    public DataOnceComplexPayload? Complex { get; set; }
    public bool ComplexStoredAsString { get; set; }
    public int IntValue { get; set; }
    public string? MissingValue { get; set; }
    public bool ExceptionStoredAsString { get; set; }
    public string? ExceptionMessage { get; set; }
}

[QuartzJob("data-once-job", Trigger = QuartzTriggerEnum.SIMPLE, IntervalSecond = 1, Standby = true)]
public sealed class DataOnceJob : BaseQuartzJob
{
    private readonly DataOnceJobState _state;

    public DataOnceJob(DataOnceJobState state)
    {
        _state = state;
    }

    protected override Task DoWorkAsync()
    {
        var args = Context.GetJobArgs<DataOncePayload>();
        _state.Args = args;

        var complex = new DataOnceComplexPayload
        {
            Name = args?.Name,
            Count = args?.Count ?? 0
        };

        Context.AddJobDataMap("complex", complex);
        _state.ComplexStoredAsString = Context.JobDetail.JobDataMap["complex"] is string;
        _state.Complex = Context.GetJobDataMap<DataOnceComplexPayload>("complex");

        Context.AddJobDataMap("number", 42);
        _state.IntValue = Context.GetJobDataMap<int>("number");
        _state.MissingValue = Context.GetJobDataMap("missing", "fallback");

        Context.AddJobException(new InvalidOperationException("boom"));
        _state.ExceptionStoredAsString = Context.JobDetail.JobDataMap[QuartzConstant.EXCEPTION] is string;
        _state.ExceptionMessage = Context.GetJobException()?.Message;

        Interlocked.Increment(ref _state.Executed);
        return Task.CompletedTask;
    }
}

public sealed class ManualLifecycleState
{
    public int Executed;
}

[QuartzJob("manual-job", JobGroup = "custom-group", Trigger = QuartzTriggerEnum.SIMPLE, IntervalSecond = 60, Standby = true)]
public sealed class ManualLifecycleJob : BaseQuartzJob
{
    private readonly ManualLifecycleState _state;

    public ManualLifecycleJob(ManualLifecycleState state)
    {
        _state = state;
    }

    protected override Task DoWorkAsync()
    {
        Interlocked.Increment(ref _state.Executed);
        return Task.CompletedTask;
    }
}

[QuartzJob("cron-job", Trigger = QuartzTriggerEnum.CRON, Cron = "0 0 8 * * ?", Standby = true)]
public sealed class CronManualJob : IJob
{
    public ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default) => default;
}

[QuartzJob(
    "recurrence-job",
    Trigger = QuartzTriggerEnum.RECURRENCE,
    RecurrenceRule = "FREQ=WEEKLY;INTERVAL=2;BYDAY=MO",
    TimeZoneId = "Asia/Shanghai",
    Standby = true)]
public sealed class RecurrenceManualJob : IJob
{
    public ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default) => default;
}

[QuartzJob(
    "unix-cron-job",
    Trigger = QuartzTriggerEnum.CRON,
    Cron = "0 4 * * 1",
    CronFormat = global::Quartz.CronFormat.Unix,
    TimeZoneId = "UTC",
    Standby = true)]
public sealed class UnixCronManualJob : IJob
{
    public ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default) => default;
}

public sealed class BlockingJobState
{
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

[QuartzJob("blocking-job", JobGroup = "running-group", Trigger = QuartzTriggerEnum.SIMPLE, IntervalSecond = 60, Standby = true)]
public sealed class BlockingJob : IJob
{
    private readonly BlockingJobState _state;

    public BlockingJob(BlockingJobState state)
    {
        _state = state;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        _state.Started.TrySetResult();
        await _state.Release.Task.WaitAsync(cancellationToken);
    }
}

public sealed class ListenerState
{
    public int JobExecuted;
    public int JobToBeExecuted;
    public int JobWasExecuted;
    public int TriggerFired;
    public int SchedulerStarted;
    public int JobScheduled;
}

[QuartzJob("listener-once-job", Trigger = QuartzTriggerEnum.SIMPLE, IntervalSecond = 1, Standby = true)]
public sealed class ListenerOnceJob : IJob
{
    private readonly ListenerState _state;

    public ListenerOnceJob(ListenerState state)
    {
        _state = state;
    }

    public ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.JobExecuted);
        return default;
    }
}

public sealed class FirstTestJobListener : JobListener
{
    private readonly ListenerState _state;

    public FirstTestJobListener(ListenerState state)
    {
        _state = state;
    }

    public override ValueTask JobToBeExecuted(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.JobToBeExecuted);
        return default;
    }

    public override ValueTask JobWasExecuted(IJobExecutionContext context, JobExecutionException jobException, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.JobWasExecuted);
        return default;
    }
}

public sealed class SecondTestJobListener : JobListener
{
    private readonly ListenerState _state;

    public SecondTestJobListener(ListenerState state)
    {
        _state = state;
    }

    public override ValueTask JobToBeExecuted(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.JobToBeExecuted);
        return default;
    }

    public override ValueTask JobWasExecuted(IJobExecutionContext context, JobExecutionException jobException, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.JobWasExecuted);
        return default;
    }
}

public sealed class TestTriggerListener : TriggerListener
{
    private readonly ListenerState _state;

    public TestTriggerListener(ListenerState state)
    {
        _state = state;
    }

    public override ValueTask TriggerFired(ITrigger trigger, IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.TriggerFired);
        return default;
    }
}

public sealed class TestSchedulerListener : SchedulerListener
{
    private readonly ListenerState _state;

    public TestSchedulerListener(ListenerState state)
    {
        _state = state;
    }

    public override ValueTask SchedulerStarted(IScheduler scheduler, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.SchedulerStarted);
        return default;
    }

    public override ValueTask JobScheduled(IScheduler scheduler, ITrigger trigger, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _state.JobScheduled);
        return default;
    }
}

public sealed class AutoStartState
{
    public int Executed;
}

[QuartzJob("auto-start-job", Trigger = QuartzTriggerEnum.SIMPLE, IntervalSecond = 1)]
public sealed class AutoStartJob : BaseQuartzJob
{
    private readonly AutoStartState _state;

    public AutoStartJob(AutoStartState state)
    {
        _state = state;
    }

    protected override Task DoWorkAsync()
    {
        Interlocked.Increment(ref _state.Executed);
        return Task.CompletedTask;
    }
}
