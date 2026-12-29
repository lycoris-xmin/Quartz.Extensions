using Quartz;
using System.Threading;
using System.Threading.Tasks;

namespace Lycoris.Quartz.Listener
{
    /// <summary>
    /// 调度器监听器基类，所有回调均返回 <see cref="ValueTask"/>。
    /// </summary>
    public class SchedulerListener : ISchedulerListener
    {
        /// <summary>
        /// 监听器名称，默认使用实现类名称。
        /// </summary>
        public virtual string Name => GetType().Name;

        /// <summary>
        /// 添加任务时触发
        /// </summary>
        public virtual ValueTask JobAdded(IScheduler scheduler, IJobDetail jobDetail, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 删除任务时触发
        /// </summary>
        public virtual ValueTask JobDeleted(IScheduler scheduler, JobKey jobKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 任务被中断时触发
        /// </summary>
        public virtual ValueTask JobInterrupted(IScheduler scheduler, JobKey jobKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 任务被中断时触发，并携带执行实例标识
        /// </summary>
        public virtual ValueTask JobInterrupted(IScheduler scheduler, JobKey jobKey, string fireInstanceId, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 暂停单个任务时触发
        /// </summary>
        public virtual ValueTask JobPaused(IScheduler scheduler, JobKey jobKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 启动单个任务时触发
        /// </summary>
        public virtual ValueTask JobResumed(IScheduler scheduler, JobKey jobKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 部署触发器时触发
        /// </summary>
        public virtual ValueTask JobScheduled(IScheduler scheduler, ITrigger trigger, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 分组任务暂停时触发
        /// </summary>
        public virtual ValueTask JobsPaused(IScheduler scheduler, string jobGroup, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 分组任务恢复时触发
        /// </summary>
        public virtual ValueTask JobsResumed(IScheduler scheduler, string jobGroup, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器被卸载时触发
        /// </summary>
        public virtual ValueTask JobUnscheduled(IScheduler scheduler, TriggerKey triggerKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度中心运行期间触发异常时触发
        /// </summary>
        public virtual ValueTask SchedulerError(IScheduler scheduler, SchedulerErrorContext errorContext, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度器处于待机模式时触发
        /// </summary>
        public virtual ValueTask SchedulerInStandbyMode(IScheduler scheduler, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度中心被停止时触发
        /// </summary>
        public virtual ValueTask SchedulerShutdown(IScheduler scheduler, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度中心触发停止时触发
        /// </summary>
        public virtual ValueTask SchedulerShuttingDown(IScheduler scheduler, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度中心启动后触发
        /// </summary>
        public virtual ValueTask SchedulerStarted(IScheduler scheduler, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度中心启动时触发
        /// </summary>
        public virtual ValueTask SchedulerStarting(IScheduler scheduler, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度数据被清空时触发
        /// </summary>
        public virtual ValueTask SchedulingDataCleared(IScheduler scheduler, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器已完成所有调度时触发
        /// </summary>
        public virtual ValueTask TriggerFinalized(IScheduler scheduler, ITrigger trigger, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器进入错误状态时触发
        /// </summary>
        public virtual ValueTask TriggerInError(IScheduler scheduler, TriggerKey triggerKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器暂停时触发
        /// </summary>
        public virtual ValueTask TriggerPaused(IScheduler scheduler, TriggerKey triggerKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器恢复时触发
        /// </summary>
        public virtual ValueTask TriggerResumed(IScheduler scheduler, TriggerKey triggerKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 任务的触发器进入错误状态时触发
        /// </summary>
        public virtual ValueTask TriggersInError(IScheduler scheduler, JobKey jobKey, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器分组暂停时触发
        /// </summary>
        public virtual ValueTask TriggersPaused(IScheduler scheduler, string triggerGroup, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器分组恢复时触发
        /// </summary>
        public virtual ValueTask TriggersResumed(IScheduler scheduler, string triggerGroup, CancellationToken cancellationToken = default) => default;
    }
}
