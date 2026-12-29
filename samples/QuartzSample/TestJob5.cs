using Lycoris.Quartz;

namespace QuartzSample
{
    [QuartzJob(
        "Unix Cron 任务",
        Trigger = QuartzTriggerEnum.CRON,
        Cron = "0 4 * * 1",
        CronFormat = Quartz.CronFormat.Unix,
        TimeZoneId = "Asia/Shanghai",
        Standby = true)]
    public class TestJob5 : BaseQuartzJob
    {
        protected override Task DoWorkAsync()
        {
            Console.WriteLine(this.Context.GetJobName());
            return Task.CompletedTask;
        }
    }
}
