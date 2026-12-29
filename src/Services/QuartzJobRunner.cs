using Microsoft.Extensions.DependencyInjection;
using Quartz;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Lycoris.Quartz.Services
{
    /// <summary>
    /// 
    /// </summary>
    public class QuartzJobRunner : IJob
    {
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="serviceProvider"></param>
        public QuartzJobRunner(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="context"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var jobType = context.JobDetail.JobType.Type;
                    var jobService = scope.ServiceProvider.GetRequiredService(jobType);
                    if (jobService == null)
                        return;

                    if (jobService is IJob job)
                        await job.Execute(context, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"execute task:{context.JobDetail.JobType.FullName} failed", ex);
            }
        }
    }
}
