using Lycoris.Quartz.Options;
using Quartz;
using System;

namespace Lycoris.Quartz.Services
{
    internal static class QuartzTriggerFactory
    {
        internal static ITrigger CreateCronTrigger(QuartzSchedulerOption sche)
        {
            var trigger = TriggerBuilder.Create();
            trigger = trigger.WithIdentity(sche.JobName, sche.JobGroup)
                             .StartAt(sche.BeginTime)
                             .WithPriority(sche.Priority);

            if (sche.EndTime.HasValue)
                trigger = trigger.EndAt(sche.EndTime);

            if (sche.CronRunOnProceed)
                trigger.WithCronSchedule(sche.Cron, b => b.WithMisfireInstruction(CronTriggerMisfireInstruction.FireAndProceed));
            else
                trigger.WithCronSchedule(sche.Cron, b => b.WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing));

            return trigger.ForJob(sche.JobName, sche.JobGroup).Build();
        }

        internal static ITrigger CreateSimpleTrigger(QuartzSchedulerOption sche)
        {
            var triggerBuilder = TriggerBuilder.Create();
            triggerBuilder = triggerBuilder.WithIdentity(sche.JobName, sche.JobGroup)
                                           .StartAt(sche.BeginTime)
                                           .WithPriority(sche.Priority);

            if (sche.EndTime.HasValue)
                triggerBuilder = triggerBuilder.EndAt(sche.EndTime);

            triggerBuilder = triggerBuilder.WithSimpleSchedule(x =>
            {
                if (sche.RunTimes > 0)
                {
                    x.WithInterval(TimeSpan.FromSeconds(sche.IntervalSecond))
                     .WithRepeatCount(sche.RunTimes)
                     .WithMisfireInstruction(SimpleTriggerMisfireInstruction.FireNow);
                }
                else
                {
                    x.WithInterval(TimeSpan.FromSeconds(sche.IntervalSecond))
                     .RepeatForever()
                     .WithMisfireInstruction(SimpleTriggerMisfireInstruction.FireNow);
                }
            });

            return triggerBuilder.ForJob(sche.JobName, sche.JobGroup).Build();
        }
    }
}
