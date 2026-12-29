using Lycoris.Quartz.Constant;
using Quartz;
using System;

namespace Lycoris.Quartz.Options
{
    /// <summary>
    /// 
    /// </summary>
    public class QuartzSchedulerOption
    {
        /// <summary>
        /// 
        /// </summary>
        public Type JobType { get; internal set; }

        /// <summary>
        /// 待机任务
        /// </summary>
        public bool Standby { get; set; }

        /// <summary>
        /// 作业名称
        /// </summary>
        public string JobName { get; set; }

        /// <summary>
        /// 分组名称
        /// </summary>
        public string JobGroup { get; set; } = QuartzConstant.JOB_DEFAULT_GROUP;

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTimeOffset BeginTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTimeOffset? EndTime { get; set; }

        /// <summary>
        /// 定时设置(Cron)
        /// </summary>
        public string Cron { get; set; } = "";

        /// <summary>
        /// Cron 表达式格式，默认为 Quartz 格式；可设置为 <see cref="CronFormat.Unix"/> 以使用五字段表达式
        /// </summary>
        public CronFormat CronFormat { get; set; } = CronFormat.Quartz;

        /// <summary>
        /// 时区 Id（如 Asia/Shanghai、UTC），为空时使用调度器/系统本地时区
        /// </summary>
        public string TimeZoneId { get; set; }

        /// <summary>
        /// RFC 5545 重复规则（RRULE），例如 FREQ=WEEKLY;INTERVAL=2;BYDAY=MO
        /// </summary>
        public string RecurrenceRule { get; set; } = "";

        /// <summary>
        /// 执行次数（默认无限循环）
        /// </summary>
        public int RunTimes { get; set; }

        /// <summary>
        /// 执行间隔时间,单位秒（如果有Cron,则IntervalSecond失效）
        /// </summary>
        public int IntervalSecond { get; set; }

        /// <summary>
        /// 触发器类型
        /// </summary>
        public QuartzTriggerEnum Trigger { get; set; }

        /// <summary>
        /// 任务备注
        /// </summary>
        public string Remark { get; set; } = "";

        /// <summary>
        /// 
        /// </summary>
        public string JsonMap { get; set; } = "";

        /// <summary>
        /// 
        /// </summary>
        public string Args { get; set; }

        /// <summary>
        /// Cron / RRULE
        /// 如果错过了某次调度（比如程序不在运行，或调度器尚未启动），那么启动后立即执行一次任务，然后按原计划继续执行。
        /// </summary>
        public bool CronRunOnProceed { get; set; } = false;

        /// <summary>
        /// 禁止并发执行（只有上一个任务完成才会执行下一次任务）
        /// 默认：false
        /// </summary>
        public bool DisallowConcurrentExecution { get; set; } = false;

        /// <summary>
        /// 触发器优先级，数值越大优先级越高
        /// 默认：5
        /// </summary>
        public int Priority { get; set; } = 5;
    }
}
