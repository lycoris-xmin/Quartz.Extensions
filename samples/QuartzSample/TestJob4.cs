using Lycoris.Quartz;

namespace QuartzSample
{
    [QuartzJob(
        "重复规则任务",
        Trigger = QuartzTriggerEnum.RECURRENCE,
        RecurrenceRule = "FREQ=WEEKLY;INTERVAL=2;BYDAY=MO",
        TimeZoneId = "Asia/Shanghai",
        Standby = true)]
    public class TestJob4 : BaseQuartzJob
    {
        protected override Task DoWorkAsync()
        {
            Console.WriteLine(this.Context.GetJobName());
            return Task.CompletedTask;
        }
    }
}
