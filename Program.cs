// Program.cs
using System.CommandLine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;
using Dataverse.SchemaSync.Config;
using Dataverse.SchemaSync.Services;

var root = new RootCommand("T-SQL/PGSQL ⇒ Dataverse schema sync");

var envOpt = new Option<string>("--env", "Environment key in appsettings.json (e.g., TIGER or PGDEV)") { IsRequired = true };
var includeOpt = new Option<string[]>("--include", () => Array.Empty<string>(), "Optional table filters (exact or regex)");
var excludeOpt = new Option<string[]>("--exclude", () => Array.Empty<string>(), "Optional table exclusion filters (regex)");
var dryRunOpt = new Option<bool>("--dry-run", "Show the plan without making changes");
var yesOpt = new Option<bool>("--yes", "Auto-confirm destructive actions");

var plan = new Command("plan", "Diff SQL schema → Dataverse model and print actions");
plan.AddOption(envOpt);
plan.AddOption(includeOpt);
plan.AddOption(excludeOpt);

var apply = new Command("apply", "Apply schema to Dataverse (create entities/attributes).");
apply.AddOption(envOpt);
apply.AddOption(includeOpt);
apply.AddOption(excludeOpt);
apply.AddOption(dryRunOpt);

var delete = new Command("delete", "Bulk delete all records from listed entities.");
var entitiesArg = new Argument<string[]>("entities", "Entity logical names to wipe (comma or space-separated)");
delete.AddOption(envOpt);
delete.AddArgument(entitiesArg);
delete.AddOption(yesOpt);

var publish = new Command("publish", "Publish customizations (targeted in future; all for now).");
publish.AddOption(envOpt);

root.Add(plan); root.Add(apply); root.Add(delete); root.Add(publish);

// Host + DI
var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                     .AddEnvironmentVariables();
builder.Services.Configure<AppSettings>(builder.Configuration);
builder.Services.AddSingleton<SqlSchemaReader>();
builder.Services.AddSingleton<PostgresSchemaReader>();
builder.Services.AddSingleton<DataverseMetadataCache>();
builder.Services.AddSingleton<DataverseApplier>();
builder.Services.AddSingleton<BulkDeleteService>();
builder.Services.AddSingleton<PublishService>();
builder.Services.AddSingleton<TypeMapper>();

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();
builder.Services.AddLogging(lb => lb.AddSerilog(Log.Logger, true));

var host = builder.Build();

// plan
plan.SetHandler(async (string envKey, string[] include, string[] exclude) =>
{
    var cfg = LoadEnv(host, envKey);
    var cache = host.Services.GetRequiredService<DataverseMetadataCache>();
    var mapper = host.Services.GetRequiredService<TypeMapper>();
    var applier = host.Services.GetRequiredService<DataverseApplier>();

    ISchemaReader reader = cfg.Provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
        ? host.Services.GetRequiredService<PostgresSchemaReader>()
        : host.Services.GetRequiredService<SqlSchemaReader>();

    var model = await reader.ReadSchema(cfg, include, exclude);
    await cache.Initialize(cfg);

    var planItems = applier.BuildPlan(cfg, model, cache, mapper);
    PrintPlan(planItems);
}, envOpt, includeOpt, excludeOpt);

// apply
apply.SetHandler(async (string envKey, string[] include, string[] exclude, bool dryRun) =>
{
    var cfg = LoadEnv(host, envKey);
    var cache = host.Services.GetRequiredService<DataverseMetadataCache>();
    var mapper = host.Services.GetRequiredService<TypeMapper>();
    var applier = host.Services.GetRequiredService<DataverseApplier>();

    ISchemaReader reader = cfg.Provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
        ? host.Services.GetRequiredService<PostgresSchemaReader>()
        : host.Services.GetRequiredService<SqlSchemaReader>();

    var model = await reader.ReadSchema(cfg, include, exclude);
    await cache.Initialize(cfg);

    var planItems = applier.BuildPlan(cfg, model, cache, mapper);
    PrintPlan(planItems);

    if (dryRun || planItems.Count == 0) return;
    await applier.ApplyAsync(cfg, planItems);
}, envOpt, includeOpt, excludeOpt, dryRunOpt);

// delete
delete.SetHandler(async (string envKey, string[] entities, bool yes) =>
{
    var cfg = LoadEnv(host, envKey);
    if (!yes)
    {
        Console.WriteLine("Refusing to delete without --yes. No action taken.");
        return;
    }
    var del = host.Services.GetRequiredService<BulkDeleteService>();
    var jobId = await del.BulkDeleteAsync(cfg, entities);
    Console.WriteLine($"Bulk delete submitted. JobId: {jobId}");
}, envOpt, entitiesArg, yesOpt);

// publish
publish.SetHandler(async (string envKey) =>
{
    var cfg = LoadEnv(host, envKey);
    var pub = host.Services.GetRequiredService<PublishService>();
    await pub.PublishAsync(cfg);
}, envOpt);

await root.InvokeAsync(args);

// Helpers
static EnvironmentConfig LoadEnv(IHost host, string key)
{
    var settings = host.Services.GetRequiredService<IOptions<AppSettings>>().Value;
    if (!settings.Environments.TryGetValue(key, out var env))
        throw new InvalidOperationException($"Environment '{key}' not found in configuration.");
    return env;
}

static void PrintPlan(List<Dataverse.SchemaSync.Config.PlanItem> items)
{
    foreach (var i in items)
        Console.WriteLine($"[{i.Kind}] {i.Description}");
    Console.WriteLine(items.Count == 0 ? "No changes needed ✅" : $"Total operations: {items.Count}");
}
