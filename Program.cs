// using System;
// using Dapper;
// using System.Threading.Tasks;
// using Microsoft.Extensions.Configuration;
// using Microsoft.Extensions.DependencyInjection;
// using Microsoft.Extensions.Hosting;
// using ProductDataIngestion.Repositories;
// using ProductDataIngestion.Services;
// using ProductDataIngestion.Utils;

// namespace ProductDataIngestion
// {
//     public static class Program
//     {
//         public static async Task<int> Main(string[] args)
//         {
//             DefaultTypeMap.MatchNamesWithUnderscores = true;
//             using IHost host = Host.CreateDefaultBuilder(args)
//                 .ConfigureAppConfiguration((context, config) =>
//                 {
//                     // 支持环境变量（优先），也可以保留 UseDefaultBuilder 的 appsettings.json 支持
//                     config.AddEnvironmentVariables();
//                 })
//                 .ConfigureServices((context, services) =>
//                 {
//                     var configuration = context.Configuration;
//                     string connectionString = "Host=localhost;Port=25432;Database=purchase_system;Username=postgres;Password=user";

//                     // === Repository 注册 ===
//                     services.AddScoped<IClProductAttrRepository>(_ => new ClProductAttrRepository(connectionString));
//                     services.AddScoped<IAttributeDefinitionRepository>(_ => new AttributeDefinitionRepository(connectionString));
//                     services.AddScoped<ICleansePolicyRepository>(_ => new CleansePolicyRepository(connectionString));
//                     services.AddScoped<IRefTableMapRepository>(_ => new RefTableMapRepository(connectionString));
//                     services.AddScoped<IBrandSourceMapRepository>(_ => new BrandSourceMapRepository(connectionString));
//                     services.AddScoped<IMBrandGRepository>(_ => new MBrandGRepository(connectionString));
//                     services.AddScoped<IMCompanyRepository>(_ => new MCompanyRepository(connectionString));
//                     services.AddScoped<IAttrSourceMapRepository>(_ => new AttrSourceMapRepository(connectionString));
//                     services.AddScoped<ICategorySourceMapRepository>(_ => new CategorySourceMapRepository(connectionString));
//                     services.AddScoped<IMCategoryGRepository>(_ => new MCategoryGRepository(connectionString));
//                     services.AddScoped<IMListItemGRepository>(_ => new MListItemGRepository(connectionString));
//                     services.AddScoped<IRefResolverRepository>(_ => new RefResolverRepository(connectionString));
//                     services.AddScoped<IMCleanseRuleSetRepository>(_ => new MCleanseRuleSetRepository(connectionString));
//                     services.AddScoped<IAttrSourceMapRepository>(_ => new AttrSourceMapRepository(connectionString));
//                     services.AddScoped<IMListItemGRepository>(_ => new MListItemGRepository(connectionString));
//                     services.AddScoped<IRefResolverRepository>(_ => new RefResolverRepository(connectionString));
//                     services.AddScoped<IMCleanseRuleSetRepository>(_ => new MCleanseRuleSetRepository(connectionString));

//                     // === Service 注册 ===
//                     services.AddScoped<CleansingService>();
//                 })

//                 .Build();

//             try
//             {
//                 // 使用 scope 执行一次性任务
//                 using var scope = host.Services.CreateScope();
//                 var svc = scope.ServiceProvider.GetRequiredService<CleansingService>();

//                 Logger.Info("初期化を開始します...");
//                 await svc.InitializeAsync();

//                 Logger.Info("全ての属性データの処理を開始します...");
//                 await svc.ProcessAllAttributesAsync();

//                 Logger.Info("全ての処理が完了しました。");
//                 return 0;
//             }
//             catch (Exception ex)
//             {
//                 Logger.Error($"エラー：{ex}");
//                 return 1;
//             }
//             finally
//             {
//                 // 可选择等待 host 停止或直接退出
//                 await host.StopAsync();
//             }
//         }
//     }
// }
using System;
using Dapper;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProductDataIngestion.Repositories;
using ProductDataIngestion.Services;
using ProductDataIngestion.Utils;

namespace ProductDataIngestion
{
    public static class Program
    {
        public static async Task<int> Main(string[] args)
        {
            DefaultTypeMap.MatchNamesWithUnderscores = true;

            using IHost host = Host.CreateDefaultBuilder(args)
                .ConfigureAppConfiguration((context, config) =>
                {
                    config.AddEnvironmentVariables();
                })
                .ConfigureServices((context, services) =>
                {
                    var configuration = context.Configuration;
                    string connectionString =
                        "Host=localhost;Port=25432;Database=purchase_system;Username=postgres;Password=user";

                    // === Repository 注册 ===
                    services.AddScoped<IClProductAttrRepository>(_ => new ClProductAttrRepository(connectionString));
                    services.AddScoped<IAttributeDefinitionRepository>(_ => new AttributeDefinitionRepository(connectionString));
                    services.AddScoped<ICleansePolicyRepository>(_ => new CleansePolicyRepository(connectionString));
                    services.AddScoped<IRefTableMapRepository>(_ => new RefTableMapRepository(connectionString));
                    services.AddScoped<IBrandSourceMapRepository>(_ => new BrandSourceMapRepository(connectionString));
                    services.AddScoped<IMBrandGRepository>(_ => new MBrandGRepository(connectionString));
                    services.AddScoped<IMCompanyRepository>(_ => new MCompanyRepository(connectionString));
                    services.AddScoped<IAttrSourceMapRepository>(_ => new AttrSourceMapRepository(connectionString));
                    services.AddScoped<ICategorySourceMapRepository>(_ => new CategorySourceMapRepository(connectionString));
                    services.AddScoped<IMCategoryGRepository>(_ => new MCategoryGRepository(connectionString));
                    services.AddScoped<IMListItemGRepository>(_ => new MListItemGRepository(connectionString));
                    services.AddScoped<IRefResolverRepository>(_ => new RefResolverRepository(connectionString));
                    services.AddScoped<IMCleanseRuleSetRepository>(_ => new MCleanseRuleSetRepository(connectionString));
                    services.AddScoped<IBatchRunRepository>(_ => new BatchRunRepository(connectionString));

                    // === Service 注册 ===
                    services.AddScoped<CleansingService>();
                })
                .Build();

            try
            {
                // 使用 scope 执行一次性任务
                using var scope = host.Services.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<CleansingService>();

                Logger.Info("初期化を開始します...");
                await svc.InitializeAsync();

                // === ✅ 这里获取 batchId ===
                // 优先从命令行参数 args[0] 读取，否则用默认值（仅测试用）
                var batchId = args.Length > 0 ? args[0] : "KM20251023A";

                Logger.Info($"Batch処理を開始します... (batch_id={batchId})");

                await svc.StartCleanseAsync(batchId);
                await svc.ProcessAllAttributesAsync(batchId);

                Logger.Info("全ての処理が完了しました。");
                return 0;
            }
            catch (Exception ex)
            {
                Logger.Error($"エラー：{ex}");
                return 1;
            }
            finally
            {
                await host.StopAsync();
            }
        }
    }
}
