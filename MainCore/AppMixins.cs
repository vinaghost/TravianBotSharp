using FluentValidation;

using MainCore.Features.Update;
using MainCore.Shared.Behaviors;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Serilog;
using Serilog.Events;
using Serilog.Templates;

[assembly: Behaviors(
    typeof(AccountDataLoggingBehavior<,>),
    typeof(TaskNameLoggingBehavior<,>),
    typeof(CommandLoggingBehavior<,>),
    //typeof(ErrorLoggingBehavior<,>),
    typeof(AccountTaskBehavior<,>),
    typeof(VillageTaskBehavior<,>)
)]

namespace MainCore
{
    public static class AppMixins
    {
        private static IHostBuilder ConfigureLogging(this IHostBuilder hostBuilder) =>
            hostBuilder.ConfigureServices(services =>
            {
                services.AddSerilog(c => c
                    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                    .Filter.ByExcluding("SourceContext like 'ReactiveUI.POCOObservableForProperty' and Contains(@m, 'WhenAny will only return a single value')")
                    .WriteTo.Map("Account", "Other", (acc, wt) =>
                    {
                        wt.File(new ExpressionTemplate("[{@t:HH:mm:ss} {@l:u3}{#if SourceContext is not null} ({SourceContext}){#end}] {@m}\n{@x}"),
                            path: $"./logs/log-{acc}-.txt",
                            rollingInterval: RollingInterval.Day);
                        wt.LogSink();
                    })
                    .Enrich.FromLogContext());
            });

        private const string _connectionString = "DataSource=TBS.db;Cache=Shared";

        private static IHostBuilder ConfigureDbContext(this IHostBuilder hostBuilder) =>
            hostBuilder.ConfigureServices((hostContext, services) =>
            {
                services.AddPooledDbContextFactory<AppDbContext>(options => options
                    .EnableSensitiveDataLogging(hostContext.HostingEnvironment.IsDevelopment())
                    .UseSqlite(_connectionString, o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
            });

        public static IHostBuilder ConfigureServices(this IHostBuilder hostBuilder) =>
            hostBuilder.ConfigureServices(services =>
            {
                services.AddMainCore();
                services.AddValidatorsFromAssembly(typeof(AppMixins).Assembly, ServiceLifetime.Singleton);
                services.AddMainCoreHandlers();
            });

        public static IHostBuilder GetHostBuilder()
        {
            var hostBuilder = Host.CreateDefaultBuilder()
                .ConfigureLogging()
                .ConfigureDbContext()
                .ConfigureServices();
            return hostBuilder;
        }
    }
}