using Quartz;
using System.Threading;
using System.Threading.Tasks;

namespace Lycoris.Quartz.Listener
{
    /// <summary>
    /// 
    /// </summary>
    public class TriggerListener : ITriggerListener
    {
        /// <summary>
        /// 
        /// </summary>
        public virtual string Name => GetType().Name;

        /// <summary>
        /// 调度任务触发执行完方法时候，调用该方法
        /// </summary>
        /// <param name="trigger"></param>
        /// <param name="context"></param>
        /// <param name="triggerInstructionCode"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public virtual ValueTask TriggerComplete(ITrigger trigger, IJobExecutionContext context, SchedulerInstruction triggerInstructionCode, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 调度任务触发执行方法时候，调用该方法
        /// </summary>
        /// <param name="trigger"></param>
        /// <param name="context"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public virtual ValueTask TriggerFired(ITrigger trigger, IJobExecutionContext context, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器错过触发时候，调用该方法
        /// </summary>
        /// <param name="trigger"></param>
        /// <param name="scheduler"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public virtual ValueTask TriggerMisfired(ITrigger trigger, IScheduler scheduler, CancellationToken cancellationToken = default) => default;

        /// <summary>
        /// 触发器触发后，但是调度中心向监听器确认是否要暂停执行调度任务
        /// </summary>
        /// <param name="trigger"></param>
        /// <param name="context"></param>
        /// <param name="cancellationToken"></param>
        /// <returns>false-继续执行，true-不执行</returns>
        public virtual ValueTask<bool> VetoJobExecution(ITrigger trigger, IJobExecutionContext context, CancellationToken cancellationToken = default) => ValueTask.FromResult(false);
    }
}
