namespace Dataverse.SchemaSync.Config
{
    public class AppSettings
    {
        public Dictionary<string, EnvironmentConfig> Environments { get; set; } = new();
    }

    public class EnvironmentConfig
    {
        public string Provider { get; set; } = "SqlServer"; // "SqlServer" | "Postgres"
        public string PublisherPrefix { get; set; } = "new";
        public string SolutionUniqueName { get; set; } = "";
        public string DataverseConnectionString { get; set; } = "";
        public string SqlConnectionString { get; set; } = "";
        public string SqlSchema { get; set; } = "dbo";
        public string[] IncludeTables { get; set; } = Array.Empty<string>();
        public string[] StripTableSuffixes { get; set; } = Array.Empty<string>();
        public string[] StripColumnPrefixes { get; set; } = Array.Empty<string>();
    }

    public enum PlanKind { CreateEntity, CreateAttribute, SkipExists }
    public record PlanItem(PlanKind Kind, string Description, Action? Apply = null);
}
