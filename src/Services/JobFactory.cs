using Microsoft.Extensions.DependencyInjection;
using Quartz;
using Quartz.Extensibility;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Lycoris.Quartz.Services
{
    /// <summary>
    /// Quartz 3 风格的任务工厂适配。Quartz 4 已内置基于依赖注入的作用域任务工厂，
    /// AddQuartzSchedulerCenter 不再注册此类型。
    /// </summary>
    public class JobFactory : IJobFactory
    {
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="serviceProvider"></param>
        public JobFactory(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="bundle"></param>
        /// <param name="scheduler"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public ValueTask<JobScope> CreateJob(TriggerFiredBundle bundle, IScheduler scheduler, CancellationToken cancellationToken = default)
        {
            var runner = _serviceProvider.GetRequiredService<QuartzJobRunner>();
            return new ValueTask<JobScope>(new JobScope(runner));
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="scope"></param>
        /// <param name="cancellationToken"></param>
        public ValueTask ReturnJob(JobScope scope, CancellationToken cancellationToken = default) => default;
    }
}
