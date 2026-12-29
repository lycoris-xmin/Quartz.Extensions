namespace Lycoris.Quartz
{
    /// <summary>
    /// 
    /// </summary>
    public enum QuartzTriggerEnum
    {
        /// <summary>
        /// Cron定时器
        /// </summary>
        CRON = 0,
        /// <summary>
        /// 普通定时器
        /// </summary>
        SIMPLE = 1,
        /// <summary>
        /// RFC 5545 重复规则触发器（RRULE）
        /// </summary>
        RECURRENCE = 2
    }
}
