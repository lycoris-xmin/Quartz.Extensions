using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Quartz;
using System;
using System.Linq;

namespace Lycoris.Quartz.AspNetCore
{
    /// <summary>
    /// Quartz 4 运维能力注册与端点映射扩展。
    /// </summary>
    public static class QuartzWebExtensions
    {
        /// <summary>
        /// 注册 Quartz HTTP API / Dashboard 所需的服务。需要在 WebApplicationBuilder 阶段调用。
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configure"></param>
        /// <returns></returns>
        public static IServiceCollection AddQuartzSchedulerCenterWeb(this IServiceCollection services, Action<QuartzWebOptions> configure = null)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            var options = new QuartzWebOptions();
            configure?.Invoke(options);
            services.AddSingleton(options);

            if (options.EnableHttpApi)
            {
                services.AddQuartzHttpApi(http =>
                {
                    if (!string.IsNullOrWhiteSpace(options.HttpApiPath))
                        http.ApiPath = options.HttpApiPath;

                    http.ReadOnly = options.HttpApiReadOnly;
                    http.MaxPageSize = options.HttpApiMaxPageSize;
                    http.EventStreamHeartbeatInterval = options.HttpApiEventStreamHeartbeatInterval;
                    http.IncludeStackTraceInProblemDetails = options.HttpApiIncludeStackTraceInProblemDetails;
                    http.OperationAuthorizationPolicy = options.HttpApiOperationAuthorizationPolicy;
                    http.SchedulerAuthorizationPolicy = options.HttpApiSchedulerAuthorizationPolicy;
                    http.IsJobTypeAllowed = options.HttpApiIsJobTypeAllowed;

                    foreach (var origin in options.HttpApiAllowedOrigins)
                        http.AllowedOrigins.Add(origin);
                });
            }

            if (options.EnableDashboard)
            {
                services.AddQuartzDashboard(dashboard =>
                {
                    if (!string.IsNullOrWhiteSpace(options.DashboardPath))
                        dashboard.DashboardPath = options.DashboardPath;

                    dashboard.ReadOnly = options.DashboardReadOnly;
                    dashboard.ApplicationPath = options.DashboardApplicationPath;
                    dashboard.ApplicationName = options.DashboardApplicationName;
                    dashboard.OperationAuthorizationPolicy = options.DashboardOperationAuthorizationPolicy;
                    dashboard.SchedulerAuthorizationPolicy = options.DashboardSchedulerAuthorizationPolicy;
                    dashboard.HistoryRetention = options.DashboardHistoryRetention;
                    dashboard.HistoryMaxEntriesPerScheduler = options.DashboardHistoryMaxEntriesPerScheduler;
                    dashboard.ClusterDetectionInterval = options.DashboardClusterDetectionInterval;
                    dashboard.IsJobTypeAllowed = options.DashboardIsJobTypeAllowed;

                    if (!options.DashboardAllowAnonymous && !string.IsNullOrWhiteSpace(options.DashboardAuthorizationPolicy))
                        dashboard.AuthorizationPolicy = options.DashboardAuthorizationPolicy;
                });
            }

            return services;
        }

        /// <summary>
        /// 映射已启用的 Quartz HTTP API、Dashboard 与健康检查端点。需要在 WebApplication 构建后调用。
        /// </summary>
        /// <param name="app"></param>
        /// <returns></returns>
        public static WebApplication MapQuartzSchedulerCenterWeb(this WebApplication app)
        {
            if (app == null)
                throw new ArgumentNullException(nameof(app));

            var options = app.Services.GetService<QuartzWebOptions>()
                ?? throw new InvalidOperationException("Call AddQuartzSchedulerCenterWeb before MapQuartzSchedulerCenterWeb.");

            if (options.EnableDashboard)
            {
                if (options.UseAntiforgery)
                    app.UseAntiforgery();

                if (options.MapDashboardStaticAssets)
                    app.MapStaticAssets();

                var dashboard = app.MapQuartzDashboard(options.DashboardPath);
                ApplyAuthorization(
                    dashboard,
                    options.DashboardAllowAnonymous,
                    options.DashboardRequireAuthorization,
                    options.DashboardAuthorizationPolicy);
            }

            if (options.EnableHttpApi)
            {
                var api = app.MapQuartzHttpApi(options.HttpApiPath);
                ApplyAuthorization(
                    api,
                    options.HttpApiAllowAnonymous,
                    options.HttpApiRequireAuthorization,
                    options.HttpApiAuthorizationPolicy);
            }

            if (!string.IsNullOrWhiteSpace(options.HealthCheckPath))
            {
                var registrations = app.Services
                    .GetService<IOptions<HealthCheckServiceOptions>>()?
                    .Value.Registrations;

                if (registrations != null && registrations.Any(IsQuartzHealthCheck))
                {
                    app.MapHealthChecks(options.HealthCheckPath, new HealthCheckOptions
                    {
                        Predicate = IsQuartzHealthCheck
                    });
                }
            }

            return app;
        }

        private static void ApplyAuthorization(
            IEndpointConventionBuilder endpoint,
            bool allowAnonymous,
            bool requireAuthorization,
            string policy)
        {
            if (allowAnonymous)
                endpoint.AllowAnonymous();
            else if (!string.IsNullOrWhiteSpace(policy))
                endpoint.RequireAuthorization(policy);
            else if (requireAuthorization)
                endpoint.RequireAuthorization();
        }

        private static bool IsQuartzHealthCheck(HealthCheckRegistration registration)
            => registration.Tags.Contains("quartz")
               || registration.Name.StartsWith("quartz-scheduler", StringComparison.Ordinal);
    }
}
