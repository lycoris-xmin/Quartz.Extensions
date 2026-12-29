using Lycoris.Quartz.Constant;
using Lycoris.Quartz.Listener;
using Lycoris.Quartz.Options;
using Lycoris.Quartz.Services;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using System;
using System.Collections.Specialized;

namespace Lycoris.Quartz
{
    /// <summary>
    /// 
    /// </summary>
    public static class QuartzBuilderExtensions
    {
        /// <summary>
        /// 添加基础调度任务服务
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        internal static IServiceCollection AddBaseQuartzSchedulerCenter(this IServiceCollection services)
        {
            services.AddSingleton<IQuartzSchedulerCenter, QuartzSchedulerCenter>();
            return services;
        }

        /// <summary>
        /// 添加Quartz调度任务服务
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerCenter(this IServiceCollection services)
            => AddQuartzSchedulerCenter(services, _ => { });

        /// <summary>
        /// 添加Quartz调度任务服务
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configure"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerCenter(this IServiceCollection services, Action<QuartzBuilder> configure)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            if (configure == null)
                throw new ArgumentNullException(nameof(configure));

            var builder = new QuartzBuilder(services);
            configure.Invoke(builder);

            var options = new NameValueCollection
            {
                { "quartz.threadPool.ThreadCount", builder.ThreadCount.ToString() },
                { "quartz.scheduler.instanceName", builder.InstanceName }
            };

            if (!string.IsNullOrEmpty(builder.JobStoreType))
            {
                options["quartz.jobStore.type"] = builder.JobStoreType;

                if (!string.IsNullOrEmpty(builder.TablePrefix))
                    options["quartz.jobStore.tablePrefix"] = builder.TablePrefix;

                if (!string.IsNullOrEmpty(builder.DataSource))
                    options["quartz.jobStore.dataSource"] = builder.DataSource;
            }

            foreach (string key in builder.Properties.Keys)
                options[key] = builder.Properties[key];

            // Quartz 4 由 DI 容器创建调度器、线程池、作业工厂与监听器。
            // 任务类在 AddQuartzSchedulerJob 中注册为 Scoped，Quartz 会为每次执行创建独立作用域。
            services.AddQuartz(options, quartz =>
            {
                if (builder.TraceRootStoreOperations.HasValue
                    || builder.RecordExceptionSpanEvents.HasValue
                    || builder.PropagateTraceContext.HasValue)
                {
                    quartz.ConfigureScheduler(scheduler =>
                    {
                        if (builder.TraceRootStoreOperations.HasValue)
                            scheduler.TraceRootStoreOperations = builder.TraceRootStoreOperations.Value;

                        if (builder.RecordExceptionSpanEvents.HasValue)
                            scheduler.RecordExceptionSpanEvents = builder.RecordExceptionSpanEvents.Value;

                        if (builder.PropagateTraceContext.HasValue)
                            scheduler.PropagateTraceContext = builder.PropagateTraceContext.Value;
                    });
                }

                if (builder.EnableJobLogScope)
                    quartz.AddJobLogScope();

                if (builder.EnableHealthChecks)
                {
                    quartz.AddQuartzHealthChecks(healthCheck =>
                    {
                        if (!healthCheck.Tags.Contains("quartz"))
                            healthCheck.Tags.Add("quartz");

                        builder.HealthCheckConfiguration?.Invoke(healthCheck);
                    });
                }

                quartz.AddJobListener<JobListener>(Array.Empty<IMatcher<JobKey>>());

                foreach (var configureListener in builder.SchedulerListenerConfigurations)
                    configureListener(quartz);

                foreach (var configureListener in builder.JobListenerConfigurations)
                    configureListener(quartz);

                foreach (var configureListener in builder.TriggerListenerConfigurations)
                    configureListener(quartz);
            });

            services.AddBaseQuartzSchedulerCenter();

            if (builder.EnableRunStandbyJobOnApplicationStart)
                services.AddHostedService<DefaultQuartzJobHostedService>();

            return services;
        }

        /// <summary>
        /// 添加调度任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerJob<T>(this IServiceCollection services) where T : IJob
        {
            var job = QuartzJobHelper.GetJob<T>();

            var option = ToSchedulerOption(job);

            services.AddScoped(job.JobType);
            services.AddSingleton(option);

            return services;
        }

        /// <summary>
        /// 添加调度任务
        /// </summary>
        /// <param name="services"></param>
        /// <param name="jobTypes"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerJob(this IServiceCollection services, params Type[] jobTypes)
        {
            var jobs = QuartzJobHelper.GetJobs(jobTypes);
            if (jobs.Count > 0)
            {
                foreach (var item in jobs)
                {
                    services.AddScoped(item.JobType);

                    var option = ToSchedulerOption(item);

                    services.AddSingleton(option);
                }
            }

            return services;
        }

        /// <summary>
        /// 添加调度任务
        /// </summary>
        /// <param name="services"></param>
        /// <param name="jobType"></param>
        /// <param name="configure"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerJob(this IServiceCollection services, Type jobType, Action<QuartzSchedulerOption> configure)
        {
            var job = QuartzJobHelper.GetJob(jobType, false);

            var option = new QuartzSchedulerOption
            {
                JobType = job.JobType
            };

            configure.Invoke(option);

            services.AddScoped(job.JobType);
            services.AddSingleton(option);

            return services;
        }

        /// <summary>
        /// 添加调度任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="services"></param>
        /// <param name="configure"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerJob<T>(this IServiceCollection services, Action<QuartzSchedulerOption> configure) where T : IJob
        {
            var job = QuartzJobHelper.GetJob<T>(false);

            var option = new QuartzSchedulerOption
            {
                JobType = job.JobType
            };

            configure.Invoke(option);

            services.AddScoped(job.JobType);
            services.AddSingleton(option);

            return services;
        }

        /// <summary>
        /// 从程序集中扫描并注册所有带 QuartzJobAttribute 的调度任务
        /// </summary>
        /// <param name="services"></param>
        /// <param name="assembly"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerJobsFromAssembly(this IServiceCollection services, System.Reflection.Assembly assembly)
        {
            var jobs = QuartzJobHelper.GetJobsByAssembly(assembly);

            foreach (var item in jobs)
            {
                services.AddScoped(item.JobType);
                services.AddSingleton(ToSchedulerOption(item));
            }

            return services;
        }

        /// <summary>
        /// 将 QuartzJobType 映射为 QuartzSchedulerOption
        /// </summary>
        /// <param name="job"></param>
        /// <returns></returns>
        private static QuartzSchedulerOption ToSchedulerOption(QuartzJobType job)
        {
            var s = job.JobSettings;
            return new QuartzSchedulerOption
            {
                JobType = job.JobType,
                Standby = s.Standby,
                BeginTime = new DateTime(2000, 1, 1),
                Trigger = s.Trigger,
                Cron = s.Cron,
                IntervalSecond = s.IntervalSecond,
                RunTimes = s.RunTimes,
                JobGroup = string.IsNullOrEmpty(s.JobGroup) ? QuartzConstant.JOB_DEFAULT_GROUP : s.JobGroup,
                JobName = s.JobName,
                CronRunOnProceed = s.CronRunOnProceed,
                CronFormat = s.CronFormat,
                TimeZoneId = s.TimeZoneId,
                RecurrenceRule = s.RecurrenceRule
            };
        }
    }
}
