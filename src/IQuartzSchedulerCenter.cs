using Lycoris.Quartz.Options;
using Quartz;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Lycoris.Quartz
{
    /// <summary>
    /// 
    /// </summary>
    public interface IQuartzSchedulerCenter
    {
        /// <summary>
        /// 开启调度器
        /// </summary>
        /// <returns></returns>
        Task<bool> StartScheduleAsync();

        /// <summary>
        /// 停止调度器
        /// </summary>
        Task<bool> StopScheduleAsync();

        /// <summary>
        /// 添加工作任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        Task AddJobAsync<T>() where T : IJob;

        /// <summary>
        /// 添加工作任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sche"></param>
        /// <returns></returns>
        Task AddJobAsync<T>(QuartzSchedulerOption sche) where T : IJob;

        /// <summary>
        /// 添加工作任务
        /// </summary>
        /// <param name="sche"></param>
        /// <returns></returns>
        Task AddJobAsync(QuartzSchedulerOption sche);

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        Task AddOnceJobAsync<T>() where T : IJob;

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TArgs"></typeparam>
        /// <param name="args">任务启动参数</param>
        /// <returns></returns>
        Task AddOnceJobAsync<T, TArgs>(TArgs args) where T : IJob where TArgs : class;

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TArgs"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <returns></returns>
        Task AddOnceJobAsync<T, TArgs>(TArgs args, string jobKey) where T : IJob where TArgs : class;

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TArgs"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        Task AddOnceJobAsync<T, TArgs>(TArgs args, string jobKey, string jobGroup) where T : IJob where TArgs : class;

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="args">任务启动参数</param>
        /// <returns></returns>
        Task AddOnceJobAsync<T>(string args) where T : IJob;

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <returns></returns>
        Task AddOnceJobAsync<T>(string args, string jobKey) where T : IJob;

        /// <summary>
        /// 添加单次执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="args"></param>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        Task AddOnceJobAsync<T>(string args, string jobKey, string jobGroup) where T : IJob;

        /// <summary>
        /// 启动任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        Task StartJobAsync(string jobKey, string jobGroup = "");

        /// <summary>
        /// 暂停任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        Task StopJobAsync(string jobKey, string jobGroup = "");

        /// <summary>
        /// 移除任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        [Obsolete("Use RemoveJobAsync instead")]
        Task RemoveobAsync(string jobKey, string jobGroup = "");

        /// <summary>
        /// 移除任务
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        Task RemoveJobAsync(string jobKey, string jobGroup = "");

        /// <summary>
        /// 立即执行一次
        /// </summary>
        /// <param name="jobKey"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        Task RunJobAsync(string jobKey, string jobGroup);

        /// <summary>
        /// 手动启动所有非待机任务
        /// </summary>
        /// <returns></returns>
        Task ManualRunNonStandbyJobsAsync();

        /// <summary>
        /// 手动启动所有任务
        /// </summary>
        /// <returns></returns>
        Task ManualRunAllJobsAsync();

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        Task<List<JobDetailModel>> GetAllJobDetailsAsync();

        /// <summary>
        /// 获取任务详细信息
        /// </summary>
        /// <param name="jobName"></param>
        /// <param name="jobGroup"></param>
        /// <returns></returns>
        Task<JobDetailModel> GetJobDetailsAsync(string jobName, string jobGroup = null);

        /// <summary>
        /// 分页查询任务
        /// </summary>
        /// <param name="query"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<PagedResult<JobHeader>> QueryJobsAsync(JobQuery query = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 分页查询触发器
        /// </summary>
        /// <param name="query"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<PagedResult<TriggerHeader>> QueryTriggersAsync(TriggerQuery query = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 查询正在执行的任务实例
        /// </summary>
        /// <param name="query"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<PagedResult<FireInstance>> QueryFireInstancesAsync(FireInstanceQuery query = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取触发器状态；作业执行中返回 TriggerState.Executing
        /// </summary>
        /// <param name="jobName"></param>
        /// <param name="jobGroup"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<TriggerState> GetTriggerStateAsync(string jobName, string jobGroup = "", CancellationToken cancellationToken = default);
    }
}
