using Lycoris.Quartz.Listener;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using System;
using System.Collections.Generic;

namespace Lycoris.Quartz
{
    /// <summary>
    /// 
    /// </summary>
    public sealed class QuartzBuilder
    {
        private readonly IServiceCollection services;

        /// <summary>
        /// 线程池个数（默认为：10个）
        /// </summary>
        public int ThreadCount { get; set; } = 10;

        /// <summary>
        /// 调度器实例名称
        /// </summary>
        public string InstanceName { get; set; } = "QuartzScheduler";

        /// <summary>
        /// 表前缀（用于ADO JobStore）
        /// </summary>
        public string TablePrefix { get; set; } = "QRTZ_";

        /// <summary>
        /// JobStore 类型全名（如 "Quartz.Impl.AdoJobStore.JobStoreTX, Quartz"）
        /// </summary>
        public string JobStoreType { get; set; }

        /// <summary>
        /// 数据源连接字符串名称
        /// </summary>
        public string DataSource { get; set; }

        /// <summary>
        /// 自定义 Quartz 属性集合
        /// </summary>
        public System.Collections.Specialized.NameValueCollection Properties { get; } = new System.Collections.Specialized.NameValueCollection();

        internal List<Action<IQuartzBuilder>> SchedulerListenerConfigurations { get; } = new List<Action<IQuartzBuilder>>();
        internal List<Action<IQuartzBuilder>> JobListenerConfigurations { get; } = new List<Action<IQuartzBuilder>>();
        internal List<Action<IQuartzBuilder>> TriggerListenerConfigurations { get; } = new List<Action<IQuartzBuilder>>();

        /// <summary>
        /// ctor
        /// </summary>
        /// <param name="services"></param>
        public QuartzBuilder(IServiceCollection services) => this.services = services;

        /// <summary>
        /// 添加调度器监听
        /// </summary>
        public QuartzBuilder AddSchedulerListener<T>() where T : SchedulerListener
        {
            SchedulerListenerConfigurations.Add(quartz => quartz.AddSchedulerListener<T>());
            return this;
        }

        /// <summary>
        /// 添加调度任务监听
        /// </summary>
        public QuartzBuilder AddJobListener<T>() where T : JobListener
        {
            JobListenerConfigurations.Add(quartz => quartz.AddJobListener<T>(Array.Empty<IMatcher<JobKey>>()));
            return this;
        }

        /// <summary>
        /// 添加调度触发器监听
        /// </summary>
        public QuartzBuilder AddTriggerListener<T>() where T : TriggerListener
        {
            TriggerListenerConfigurations.Add(quartz => quartz.AddTriggerListener<T>(Array.Empty<IMatcher<TriggerKey>>()));
            return this;
        }

        /// <summary>
        /// 启用程序启动时自动启动非待机定时任务
        /// 默认：<see langword="false"/> 
        /// 禁用状态下，手动启动调度器 <see cref="IQuartzSchedulerCenter.StartScheduleAsync"/> 并执行 <see cref="IQuartzSchedulerCenter.ManualRunNonStandbyJobsAsync"/> 启动待机任务
        /// </summary>
        public bool EnableRunStandbyJobOnApplicationStart { get; set; } = false;

        /// <summary>
        /// 注册 Quartz 健康检查，可通过 <see cref="HealthCheckConfiguration"/> 配置标签、过期任务容忍度等
        /// </summary>
        public bool EnableHealthChecks { get; set; } = false;

        /// <summary>
        /// 健康检查配置回调
        /// </summary>
        public Action<QuartzHealthCheckOptions> HealthCheckConfiguration { get; set; }

        /// <summary>
        /// 为每次任务执行添加日志作用域（包含任务、触发器与执行实例信息）
        /// </summary>
        public bool EnableJobLogScope { get; set; } = false;

        /// <summary>
        /// 是否记录调度器自身的 JobStore 根 span，默认由 Quartz 决定
        /// </summary>
        public bool? TraceRootStoreOperations { get; set; }

        /// <summary>
        /// 是否将异常记录为 span event，默认由 Quartz 决定
        /// </summary>
        public bool? RecordExceptionSpanEvents { get; set; }

        /// <summary>
        /// 是否把创建任务时的 Trace 上下文传递到任务执行，默认由 Quartz 决定
        /// </summary>
        public bool? PropagateTraceContext { get; set; }
    }
}
