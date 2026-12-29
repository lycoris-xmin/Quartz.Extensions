using System;
using System.Collections.Generic;

namespace Lycoris.Quartz.AspNetCore
{
    /// <summary>
    /// ASP.NET Core 运维界面配置。HTTP API 与 Dashboard 默认关闭；
    /// 开启后默认要求授权，只有显式设置 AllowAnonymous 才会放行匿名访问。
    /// </summary>
    public sealed class QuartzWebOptions
    {
        /// <summary>
        /// 是否启用 Quartz HTTP API
        /// </summary>
        public bool EnableHttpApi { get; set; }

        /// <summary>
        /// HTTP API 路由前缀，默认 /quartz-api
        /// </summary>
        public string HttpApiPath { get; set; } = "/quartz-api";

        /// <summary>
        /// 显式允许匿名访问 HTTP API。默认 false，此时必须配置认证或应用级授权策略
        /// </summary>
        public bool HttpApiAllowAnonymous { get; set; }

        /// <summary>
        /// HTTP API 入口使用的 ASP.NET Core 授权策略名称
        /// </summary>
        public string HttpApiAuthorizationPolicy { get; set; }

        /// <summary>
        /// 未指定策略时是否映射 RequireAuthorization()。默认 false；若未指定策略、未开启本项且未允许匿名，Quartz 会拒绝启动
        /// </summary>
        public bool HttpApiRequireAuthorization { get; set; }

        /// <summary>
        /// HTTP API 只读模式
        /// </summary>
        public bool HttpApiReadOnly { get; set; }

        /// <summary>
        /// HTTP API 单页最大条数
        /// </summary>
        public int HttpApiMaxPageSize { get; set; } = 1000;

        /// <summary>
        /// 按操作授权的 ASP.NET Core 策略名称
        /// </summary>
        public string HttpApiOperationAuthorizationPolicy { get; set; }

        /// <summary>
        /// 按调度器授权的 ASP.NET Core 策略名称
        /// </summary>
        public string HttpApiSchedulerAuthorizationPolicy { get; set; }

        /// <summary>
        /// 事件流心跳间隔
        /// </summary>
        public TimeSpan HttpApiEventStreamHeartbeatInterval { get; set; } = TimeSpan.FromSeconds(15);

        /// <summary>
        /// 是否在 ProblemDetails 中包含异常堆栈，仅建议开发环境使用
        /// </summary>
        public bool HttpApiIncludeStackTraceInProblemDetails { get; set; }

        /// <summary>
        /// 允许通过 HTTP API 创建/操作的任务类型白名单
        /// </summary>
        public Func<string, bool> HttpApiIsJobTypeAllowed { get; set; }

        /// <summary>
        /// 允许跨域访问 HTTP API 的来源
        /// </summary>
        public List<string> HttpApiAllowedOrigins { get; } = new List<string>();

        /// <summary>
        /// 是否启用 Quartz Dashboard
        /// </summary>
        public bool EnableDashboard { get; set; }

        /// <summary>
        /// Dashboard 路由前缀，默认 /quartz
        /// </summary>
        public string DashboardPath { get; set; } = "/quartz";

        /// <summary>
        /// 显式允许匿名访问 Dashboard。默认 false，此时必须配置认证或应用级授权策略
        /// </summary>
        public bool DashboardAllowAnonymous { get; set; }

        /// <summary>
        /// Dashboard 入口使用的 ASP.NET Core 授权策略名称
        /// </summary>
        public string DashboardAuthorizationPolicy { get; set; }

        /// <summary>
        /// 未指定策略时是否映射 RequireAuthorization()。默认 false；若未指定策略、未开启本项且未允许匿名，Quartz 会拒绝启动
        /// </summary>
        public bool DashboardRequireAuthorization { get; set; }

        /// <summary>
        /// Dashboard 按操作授权的 ASP.NET Core 策略名称
        /// </summary>
        public string DashboardOperationAuthorizationPolicy { get; set; }

        /// <summary>
        /// Dashboard 按调度器授权的 ASP.NET Core 策略名称
        /// </summary>
        public string DashboardSchedulerAuthorizationPolicy { get; set; }

        /// <summary>
        /// Dashboard 只读模式
        /// </summary>
        public bool DashboardReadOnly { get; set; }

        /// <summary>
        /// Dashboard 返回应用的路由或绝对地址
        /// </summary>
        public string DashboardApplicationPath { get; set; }

        /// <summary>
        /// Dashboard 标题中显示的应用名称
        /// </summary>
        public string DashboardApplicationName { get; set; }

        /// <summary>
        /// Dashboard 内存历史保留时长
        /// </summary>
        public TimeSpan DashboardHistoryRetention { get; set; } = TimeSpan.FromHours(24);

        /// <summary>
        /// Dashboard 每个调度器保留的最大历史条数
        /// </summary>
        public int DashboardHistoryMaxEntriesPerScheduler { get; set; } = 2000;

        /// <summary>
        /// 集群目标合并检测间隔，null 表示关闭
        /// </summary>
        public TimeSpan? DashboardClusterDetectionInterval { get; set; } = TimeSpan.FromMinutes(1);

        /// <summary>
        /// 允许通过 Dashboard 操作的任务类型白名单
        /// </summary>
        public Func<string, bool> DashboardIsJobTypeAllowed { get; set; }

        /// <summary>
        /// 映射 Dashboard 时是否同时调用 MapStaticAssets
        /// </summary>
        public bool MapDashboardStaticAssets { get; set; } = true;

        /// <summary>
        /// 映射 Dashboard 时是否调用 UseAntiforgery
        /// </summary>
        public bool UseAntiforgery { get; set; } = true;

        /// <summary>
        /// Quartz 健康检查端点路径，为空表示不自动映射；仅当已启用 Quartz 健康检查时生效
        /// </summary>
        public string HealthCheckPath { get; set; } = "/health";
    }
}
