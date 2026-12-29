using Lycoris.Quartz.Constant;
using Quartz;
using System;
using System.Collections.Generic;

namespace Lycoris.Quartz
{
    /// <summary>
    /// 
    /// </summary>
    [Obsolete("Use QuartzExtension instead")]
    public static class QuartzExtention { }

    /// <summary>
    ///
    /// </summary>
    public static class QuartzExtension
    {
        /// <summary>
        /// 获取当前任务运行唯一Id
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public static string GetJobTraceId(this IJobExecutionContext context) => GetValue(context, QuartzConstant.TRACE_ID) as string;

        /// <summary>
        /// 获取调度任务名称
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public static string GetJobName(this IJobExecutionContext context) => GetValue(context, QuartzConstant.JOB_NAME) as string ?? "";

        /// <summary>
        /// 获取任务结束时间
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public static DateTime? GetEndTime(this IJobExecutionContext context)
        {
            var val = GetValue(context, QuartzConstant.END_TIME) as string;

            if (!DateTime.TryParse(val, out DateTime dt))
                return null;

            return dt;
        }

        /// <summary>
        /// 获取任务启动参数
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public static string GetJobArgs(this IJobExecutionContext context) => GetValue(context, QuartzConstant.JOB_ARGS) as string ?? "";

        /// <summary>
        /// 获取任务启动参数
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="context"></param>
        /// <returns></returns>
        public static T GetJobArgs<T>(this IJobExecutionContext context) where T : class, new()
        {
            var value = context.GetJobArgs();
            if (string.IsNullOrWhiteSpace(value))
                return default;

            return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(value);
        }

        /// <summary>
        /// 添加调度任务错误信息
        /// </summary>
        /// <param name="context"></param>
        /// <param name="ex"></param>
        public static void AddJobException(this IJobExecutionContext context, Exception ex)
        {
            // Quartz 4 的持久化序列化器不再保存任意 Exception 对象，保存可序列化的错误信息。
            context.JobDetail.JobDataMap[QuartzConstant.EXCEPTION] = ex?.Message;
        }

        /// <summary>
        /// 获取调度任务错误信息
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public static Exception GetJobException(this IJobExecutionContext context)
        {
            var value = GetValue(context, QuartzConstant.EXCEPTION);

            return value as Exception ?? (value as string is { Length: > 0 } message ? new Exception(message) : null);
        }

        /// <summary>
        /// 添加自定义信息
        /// </summary>
        /// <param name="context"></param>
        /// <param name="key"></param>
        /// <param name="message"></param>
        public static void AddJobDataMap(this IJobExecutionContext context, string key, string message)
            => context.JobDetail.JobDataMap[key] = message;

        /// <summary>
        /// 添加自定义信息
        /// </summary>
        /// <param name="context"></param>
        /// <param name="key"></param>
        /// <param name="message"></param>
        public static void AddJobDataMap<T>(this IJobExecutionContext context, string key, T message)
        {
            if (message is null || IsQuartzNativeValue(message))
            {
                context.JobDetail.JobDataMap[key] = message;
                return;
            }

            // Quartz 4 默认序列化器只接受基础类型；自定义对象统一保存为 JSON 字符串。
            context.JobDetail.JobDataMap[key] = Newtonsoft.Json.JsonConvert.SerializeObject(message);
        }

        /// <summary>
        /// 获取自定义信息
        /// </summary>
        /// <param name="context"></param>
        /// <param name="key"></param>
        /// <param name="defaultvalue"></param>
        /// <returns></returns>
        public static string GetJobDataMap(this IJobExecutionContext context, string key, string defaultvalue = "") => GetValue(context, key) as string ?? defaultvalue;

        /// <summary>
        /// 获取自定义信息
        /// </summary>
        /// <param name="context"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public static T GetJobDataMap<T>(this IJobExecutionContext context, string key)
        {
            var value = GetValue(context, key);
            if (value == null)
                return default;

            if (value is T typed)
                return typed;

            if (value is string json)
                return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json);

            return (T)value;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="where"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        internal static JobBuilder<IJob> UsingJobDataIf(this JobBuilder<IJob> builder, bool where, string key, string value)
            => where ? builder.UsingJobData(key, value) : builder;

        private static object GetValue(IJobExecutionContext context, string key)
            => context.JobDetail.JobDataMap.TryGetValue(key, out var value) ? value : null;

        private static bool IsQuartzNativeValue(object value)
        {
            return value is string or char or bool
                or sbyte or byte or short or ushort or int or uint or long or ulong
                or float or double or decimal
                or Guid or DateTime or DateTimeOffset or DateOnly or TimeOnly or TimeSpan
                || value.GetType().IsEnum
                || value is Dictionary<string, string>;
        }
    }
}
