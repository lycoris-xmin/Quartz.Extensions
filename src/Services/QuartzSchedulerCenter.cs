using Lycoris.Quartz.Constant;
using Lycoris.Quartz.Exceptions;
using Lycoris.Quartz.Options;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Lycoris.Quartz.Services
{
    /// <summary>
    /// 
    /// </summary>
    public sealed class QuartzSchedulerCenter : IQuartzSchedulerCenter
    {
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// 调度器
        /// </summary>
        private readonly IScheduler scheduler;

        /// <summary>
        /// ctor
        /// </summary>
        /// <param name="serviceProvider"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public QuartzSchedulerCenter(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            scheduler = serviceProvider.GetRequiredService<IScheduler>();
        }

        /// <summary>
        /// 开启调度器
        /// </summary>
        /// <returns></returns>
        public async Task<bool> StartScheduleAsync()
        {
            if (scheduler.Status is SchedulerStatus.Created or SchedulerStatus.Standby)
                await scheduler.Start();

            return IsInStandbyMode(scheduler.Status);
        }

        /// <summary>
        /// 停止调度器
        /// </summary>
        public async Task<bool> StopScheduleAsync()
        {
            // 判断调度是否已经关闭
            if (scheduler.Status == SchedulerStatus.Running)
            {
                //TODO  注意：Shutdown后Start会报错,所以这里使用暂停。
                await scheduler.Standby();
            }

            return !IsInStandbyMode(scheduler.Status);
        }

        /// <summary>
        /// 添加工作任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public Task AddJobAsync<T>() where T : IJob
        {
            var settings = typeof(T).GetCustomAttribute<QuartzJobAttribute>() ?? throw new Exception($"can not found QuartzJobAttribute by current job {typeof(T).Name},unable to add job");

            var option = new QuartzSchedulerOption()
            {
                BeginTime = new DateTime(2000, 1, 1),
                Trigger = settings.Trigger,
                Cron = settings.Cron,
                IntervalSecond = settings.IntervalSecond,
                RunTimes = settings.RunTimes,
                CronFormat = settings.CronFormat,
                TimeZoneId = settings.TimeZoneId,
                RecurrenceRule = settings.RecurrenceRule,
                JobGroup = string.IsNullOrEmpty(settings.JobGroup) ? QuartzConstant.JOB_DEFAULT_GROUP : settings.JobGroup,
                JobName = settings.JobName
            };

            return AddJobAsync<T>(option);
        }

        /// <summary>
        /// 添加工作任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sche"></param>
        /// <returns></returns>
        public Task AddJobAsync<T>(QuartzSchedulerOption sche) where T : IJob
        {
            sche.JobType = typeof(T);
            return AddJobAsync(sche);
        }

        /// <summary>
        /// 添加工作任务
        /// </summary>
        /// <param name="sche"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public async Task AddJobAsync(QuartzSchedulerOption sche)
        {
            if (sche == null)
                throw new ArgumentNullException(nameof(sche));

            if (sche.JobType == null)
                throw new ArgumentException("JobType is required", nameof(sche));

            if (!IsInterfaceFrom<IJob>(sche.JobType))
                throw new Exception($"{sche.JobType.FullName} must implement 'IJob' or inherit the base class 'BaseQuartzJob'");

            if (string.IsNullOrEmpty(sche.JobGroup))
                sche.JobGroup = QuartzConstant.JOB_DEFAULT_GROUP;

            if ((sche.Trigger == QuartzTriggerEnum.SIMPLE && sche.IntervalSecond <= 0)
                || (sche.Trigger == QuartzTriggerEnum.CRON && string.IsNullOrEmpty(sche.Cron))
                || (sche.Trigger == QuartzTriggerEnum.RECURRENCE && string.IsNullOrEmpty(sche.RecurrenceRule)))
                throw new QuartzOptionException(sche.JobType, sche.Trigger);

            // 检查任务是否已存在
            var jobKey = new JobKey(sche.JobName, sche.JobGroup);

            if (await scheduler.Exists(jobKey))
                throw new Exception($"job name {sche.JobName} already exists");

            JobBuilder<IJob> jobBuilder = JobBuilder.Create().OfType(sche.JobType);

            // 定义这个工作,并将其绑定到我们的IJob实现类
            jobBuilder = jobBuilder.UsingJobData(QuartzConstant.JOB_NAME, sche.JobName)
                                   .UsingJobDataIf(!string.IsNullOrEmpty(sche.JsonMap), QuartzConstant.JSON_MAP, sche.JsonMap)
                                   .UsingJobDataIf(sche.Args != null, QuartzConstant.JOB_ARGS, sche.Args)
                                   .UsingJobData(QuartzConstant.JOB_OPTIONS, Newtonsoft.Json.JsonConvert.SerializeObject(sche))
                                   .UsingJobData(QuartzConstant.JOB_RUN_COUNT, 0L)
                                   .WithDescription(sche.Remark)
                                   .WithIdentity(sche.JobName, sche.JobGroup);

            if (sche.DisallowConcurrentExecution)
                jobBuilder.DisallowConcurrentExecution();

            var job = jobBuilder.Build();

            var trigger = sche.Trigger switch
            {
                QuartzTriggerEnum.CRON => QuartzTriggerFactory.CreateCronTrigger(sche),
                QuartzTriggerEnum.RECURRENCE => QuartzTriggerFactory.CreateRecurrenceTrigger(sche),
                _ => QuartzTriggerFactory.CreateSimpleTrigger(sche)
            };

            // 安排触发器开始作业
            await scheduler.ScheduleJob(job, trigger);
        }

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public async Task AddOnceJobAsync<T>() where T : IJob
        {
            var options = _serviceProvider.GetServices<QuartzSchedulerOption>();
            var option = options.Where(x => x.JobType == typeof(T)).SingleOrDefault()
                ?? throw new InvalidOperationException($"job {typeof(T).Name} has not been registered");

            // 检查任务是否已存在
            var job = new JobKey(option.JobName, option.JobGroup);
            if (await scheduler.Exists(job))
            {
                await scheduler.TriggerJob(job);
                return;
            }

            await AddJobAsync<T>(new QuartzSchedulerOption()
            {
                Trigger = QuartzTriggerEnum.SIMPLE,
                IntervalSecond = 1,
                RunTimes = 1,
                BeginTime = new DateTime(2000, 1, 1),
                JobName = option.JobName,
                JobGroup = string.IsNullOrEmpty(option.JobGroup) ? QuartzConstant.JOB_DEFAULT_GROUP : option.JobGroup,
                JsonMap = QuartzConstant.ONCE_JOB
            });
        }

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TArgs"></typeparam>
        /// <param name="args">启动参数</param>
        /// <returns></returns>
        public Task AddOnceJobAsync<T, TArgs>(TArgs args) where T : IJob where TArgs : class => AddOnceJobAsync<T, TArgs>(args, Guid.NewGuid().ToString("N"));

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TArgs"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <returns></returns>
        public Task AddOnceJobAsync<T, TArgs>(TArgs args, string jobKey) where T : IJob where TArgs : class
            => AddOnceJobAsync<T, TArgs>(args, jobKey, $"once-job-{Guid.NewGuid():N}");

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TArgs"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        public Task AddOnceJobAsync<T, TArgs>(TArgs args, string jobKey, string jobGroup) where T : IJob where TArgs : class
            => AddOnceJobAsync<T>(Newtonsoft.Json.JsonConvert.SerializeObject(args), jobKey, jobGroup);

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="args"></param>
        /// <returns></returns>
        public Task AddOnceJobAsync<T>(string args) where T : IJob => AddOnceJobAsync<T>(args, Guid.NewGuid().ToString("N"));

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <returns></returns>
        public Task AddOnceJobAsync<T>(string args, string jobKey) where T : IJob => AddOnceJobAsync<T>(args, jobKey, $"once-job-{Guid.NewGuid():N}");

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        public async Task AddOnceJobAsync<T>(string args, string jobKey, string jobGroup) where T : IJob
        {
            var options = _serviceProvider.GetServices<QuartzSchedulerOption>();

            var option = options.Where(x => x.JobType == typeof(T)).SingleOrDefault()
                ?? throw new InvalidOperationException($"job {typeof(T).Name} has not been registered");

            // 检查任务是否已存在
            var job = new JobKey(option.JobName, jobGroup);

            if (await scheduler.Exists(job))
            {
                if (option.Args == null)
                {
                    await scheduler.TriggerJob(job);
                    return;
                }

                var detail = await scheduler.GetJobDetail(job);

                if (detail.JobDataMap.ContainsKey(QuartzConstant.JOB_ARGS) && detail.JobDataMap.GetString(QuartzConstant.JOB_ARGS) == option.Args)
                {
                    await scheduler.TriggerJob(job);
                    return;
                }

                // 如果存在配置参数
                await scheduler.DeleteJob(job);
            }

            await AddJobAsync<T>(new QuartzSchedulerOption()
            {
                Trigger = QuartzTriggerEnum.SIMPLE,
                IntervalSecond = 1,
                RunTimes = 1,
                BeginTime = new DateTime(2000, 1, 1),
                JobName = option.JobName,
                JobGroup = jobGroup,
                Args = args,
                JsonMap = QuartzConstant.ONCE_JOB
            });
        }

        /// <summary>
        /// 启动任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        public async Task StartJobAsync(string jobKey, string jobGroup = "")
        {
            if (string.IsNullOrEmpty(jobGroup))
                jobGroup = QuartzConstant.JOB_DEFAULT_GROUP;

            //检查任务是否存在
            var job = new JobKey(jobKey, jobGroup);
            if (!await scheduler.Exists(job))
                throw new Exception($"this job {jobKey} does not exist");

            var jobDetail = await scheduler.GetJobDetail(job);
            if (jobDetail != null)
            {
                var endTime = jobDetail.JobDataMap.GetString(QuartzConstant.END_TIME);
                if (!string.IsNullOrEmpty(endTime) && DateTime.Parse(endTime) <= DateTime.Now)
                    throw new Exception($"this job {jobKey} has expired");
            }

            var state = await scheduler.GetTriggerState(new TriggerKey(jobKey, jobGroup));
            if (state is TriggerState.Normal or TriggerState.Executing or TriggerState.Blocked)
                return;

            //任务已经存在则暂停任务
            await scheduler.ResumeJob(job);
        }

        /// <summary>
        /// 暂停任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        public async Task StopJobAsync(string jobKey, string jobGroup = "")
        {
            if (string.IsNullOrEmpty(jobGroup))
                jobGroup = QuartzConstant.JOB_DEFAULT_GROUP;

            //检查任务是否存在
            var job = new JobKey(jobKey, jobGroup);
            if (!await scheduler.Exists(job))
                return;

            var state = await scheduler.GetTriggerState(new TriggerKey(jobKey, jobGroup));
            if (state == TriggerState.Paused)
                return;

            await scheduler.PauseJob(job);
        }

        /// <summary>
        /// 移除任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        [Obsolete("Use RemoveJobAsync instead")]
        public async Task RemoveobAsync(string jobKey, string jobGroup = "")
        {
            await RemoveJobAsync(jobKey, jobGroup);
        }

        /// <summary>
        /// 移除任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        public async Task RemoveJobAsync(string jobKey, string jobGroup = "")
        {
            if (string.IsNullOrEmpty(jobGroup))
                jobGroup = QuartzConstant.JOB_DEFAULT_GROUP;

            //检查任务是否存在
            var job = new JobKey(jobKey, jobGroup);
            if (!await scheduler.Exists(job))
                return;

            await scheduler.DeleteJob(job);
        }

        /// <summary>
        /// 立即执行一次现有的任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        public async Task RunJobAsync(string jobKey, string jobGroup)
        {
            if (string.IsNullOrEmpty(jobGroup))
                jobGroup = QuartzConstant.JOB_DEFAULT_GROUP;

            //检查任务是否存在
            var job = new JobKey(jobKey, jobGroup);
            if (!await scheduler.Exists(job))
                throw new Exception($"this job {jobKey} does not exist");

            await scheduler.TriggerJob(job);
        }

        /// <summary>
        /// 手动启动所有非待机任务
        /// </summary>
        /// <returns></returns>
        public async Task ManualRunNonStandbyJobsAsync()
        {
            var options = _serviceProvider.GetServices<QuartzSchedulerOption>();

            if (options.Count() == 0)
                return;

            foreach (var item in options)
            {
                if (!item.Standby)
                    await AddJobAsync(item);
            }
        }

        /// <summary>
        /// 手动启动所有任务
        /// </summary>
        /// <returns></returns>
        public async Task ManualRunAllJobsAsync()
        {
            var options = _serviceProvider.GetServices<QuartzSchedulerOption>();

            if (options.Count() == 0)
                return;

            foreach (var item in options)
                await AddJobAsync(item);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public async Task<List<JobDetailModel>> GetAllJobDetailsAsync()
        {
            var jboKeyList = new List<JobKey>();
            var list = new List<JobDetailModel>();

            var groupNames = await scheduler.GetJobGroupNames();

            foreach (var groupName in groupNames.OrderBy(t => t))
                jboKeyList.AddRange(await scheduler.GetJobKeys(GroupMatcher<JobKey>.GroupEquals(groupName)));

            foreach (var jobKey in jboKeyList.OrderBy(t => t.Name))
            {
                list.Add(await this.GetJobDetailsAsync(jobKey));
            }

            return list;
        }

        /// <summary>
        /// 任务详细信息
        /// </summary>
        /// <param name="jobName"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        public Task<JobDetailModel> GetJobDetailsAsync(string jobName, string jobGroup = null)
            => this.GetJobDetailsAsync(new JobKey(jobName, jobGroup ?? QuartzConstant.JOB_DEFAULT_GROUP));

        /// <summary>
        /// 
        /// </summary>
        /// <param name="jobKey"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public async Task<JobDetailModel> GetJobDetailsAsync(JobKey jobKey)
        {
            if (!await scheduler.Exists(jobKey))
                return null;

            var data = new JobDetailModel();

            var jobDetail = await scheduler.GetJobDetail(jobKey);
            if (jobDetail == null)
                return null;

            var trigger = (await scheduler.GetTriggersOfJob(jobKey)).FirstOrDefault();

            data.JobKey = jobDetail.Key.ToString();
            data.JobName = jobDetail.JobDataMap.GetString(QuartzConstant.JOB_NAME);
            data.JobGroup = jobKey.Group;
            data.JobDescription = jobDetail.Description;

            if (trigger != null)
            {
                data.TriggerType = trigger switch
                {
                    ISimpleTrigger => QuartzTriggerEnum.SIMPLE,
                    IRecurrenceTrigger => QuartzTriggerEnum.RECURRENCE,
                    _ => QuartzTriggerEnum.CRON
                };
                data.Status = await scheduler.GetTriggerState(trigger.Key);
                data.Cron = (trigger as ICronTrigger)?.CronExpressionString;
                data.RecurrenceRule = (trigger as IRecurrenceTrigger)?.RecurrenceRule;
                data.IntervalSeconds = (int)Math.Ceiling((trigger as ISimpleTrigger)?.RepeatInterval.TotalSeconds ?? 0);
                data.RunTimes = (trigger as ISimpleTrigger)?.RepeatCount ?? 0;
                data.BeginTime = trigger.StartTimeUtc.LocalDateTime;
                data.PreviousFireTime = trigger.PreviousFireTimeUtc?.LocalDateTime;
                data.NextFireTime = trigger.NextFireTimeUtc?.LocalDateTime;
            }
            else
            {
                data.Status = TriggerState.None;
            }

            if (jobDetail.JobDataMap.TryGetValue(QuartzConstant.END_TIME, out var endTime)
                && endTime is string value
                && DateTime.TryParse(value, out var parsedEndTime))
                data.EndTime = parsedEndTime;

            if (!jobDetail.JobDataMap.TryGetLong(QuartzConstant.JOB_RUN_COUNT, out var runCount))
                runCount = 0;

            data.RunCount = runCount;

            return data;
        }

        /// <summary>
        /// 分页查询任务。可通过 <see cref="JobQuery"/> 的 Skip、Take、IncludeTotalCount 控制分页。
        /// </summary>
        /// <param name="query"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<PagedResult<JobHeader>> QueryJobsAsync(JobQuery query = null, CancellationToken cancellationToken = default)
            => await scheduler.QueryJobs(query ?? new JobQuery(), cancellationToken);

        /// <summary>
        /// 分页查询触发器。返回的 TriggerHeader 包含状态与下次触发时间。
        /// </summary>
        /// <param name="query"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<PagedResult<TriggerHeader>> QueryTriggersAsync(TriggerQuery query = null, CancellationToken cancellationToken = default)
            => await scheduler.QueryTriggers(query ?? new TriggerQuery(), cancellationToken);

        /// <summary>
        /// 查询当前正在执行的任务实例，集群数据库存储下可看到集群内各节点。
        /// </summary>
        /// <param name="query"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<PagedResult<FireInstance>> QueryFireInstancesAsync(FireInstanceQuery query = null, CancellationToken cancellationToken = default)
            => await scheduler.QueryFireInstances(query ?? new FireInstanceQuery(), cancellationToken);

        /// <summary>
        /// 获取触发器状态。作业执行中返回 <see cref="TriggerState.Executing"/>。
        /// </summary>
        /// <param name="jobName"></param>
        /// <param name="jobGroup"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<TriggerState> GetTriggerStateAsync(string jobName, string jobGroup = "", CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(jobGroup))
                jobGroup = QuartzConstant.JOB_DEFAULT_GROUP;

            return await scheduler.GetTriggerState(new TriggerKey(jobName, jobGroup), cancellationToken);
        }

        private static bool IsInStandbyMode(SchedulerStatus status)
            => status is SchedulerStatus.Created or SchedulerStatus.Standby or SchedulerStatus.ShuttingDown;

        /// <summary>
        /// 判断一个类是否实现了某个接口（支持泛型接口）
        /// </summary>
        /// <typeparam name="T">目标接口类型</typeparam>
        /// <param name="type">需要检查的类型</param>
        /// <returns>是否实现了接口</returns>
        private static bool IsInterfaceFrom<T>(Type type)
        {
            var targetInterface = typeof(T);

            if (!targetInterface.IsInterface)
                throw new ArgumentException("T 必须是接口类型");

            // 直接从 type 获取所有接口
            var interfaces = type.GetInterfaces();
            if (interfaces == null || interfaces.Length == 0)
                return false;

            return interfaces.Any(i =>
                i == targetInterface ||                              // 直接等于
                (targetInterface.IsGenericTypeDefinition &&         // T 是开放泛型接口定义
                 i.IsGenericType &&
                 i.GetGenericTypeDefinition() == targetInterface)   // i 是泛型，并且定义相同
            );
        }
    }
}
