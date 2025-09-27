using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Dataverse.SchemaSync.Config;
using Dataverse.SchemaSync.Models;

namespace Dataverse.SchemaSync.Services
{
    public class DataverseApplier
    {
        public List<PlanItem> BuildPlan(EnvironmentConfig cfg, List<TableMeta> tables, DataverseMetadataCache cache, TypeMapper mapper)
        {
            var plan = new List<PlanItem>();

            foreach (var t in tables)
            {
                string logicalName = t.TargetEntitySchemaName.ToLowerInvariant();

                if (!cache.EntityExists(logicalName))
                {
                    plan.Add(new PlanItem(
                        PlanKind.CreateEntity,
                        $"Entity {t.TargetEntitySchemaName} (logical: {logicalName})",
                        Apply: () => CreateEntity(cache, cfg, t)));
                }
                else
                {
                    plan.Add(new PlanItem(PlanKind.SkipExists, $"Entity exists: {logicalName}"));
                }

                foreach (var c in t.Columns)
                {
                    if (c.ColumnName.Equals($"{t.TargetEntitySchemaName}Id", StringComparison.OrdinalIgnoreCase)) continue;
                    if (c.ColumnName.Contains("InsertRecord", StringComparison.OrdinalIgnoreCase)) continue;
                    if (c.ColumnName.Contains("UpdateRecord", StringComparison.OrdinalIgnoreCase)) continue;
                    if (c.ColumnName.Contains("SysStartTime", StringComparison.OrdinalIgnoreCase)) continue;
                    if (c.ColumnName.Contains("SysEndTime", StringComparison.OrdinalIgnoreCase)) continue;

                    if (!cache.AttributeExists(logicalName, c.ColumnName))
                    {
                        var copy = c; // capture
                        plan.Add(new PlanItem(
                            PlanKind.CreateAttribute,
                            $"Attribute {copy.ColumnName} on {logicalName}",
                            Apply: () => CreateAttribute(cache, cfg, logicalName, mapper.Map(copy, cfg.PublisherPrefix))));
                    }
                    else
                    {
                        plan.Add(new PlanItem(PlanKind.SkipExists, $"Attribute exists: {logicalName}.{c.ColumnName}"));
                    }
                }
            }

            return plan;
        }

        public async Task ApplyAsync(EnvironmentConfig cfg, List<PlanItem> plan)
        {
            foreach (var item in plan.Where(p => p.Apply != null))
                item.Apply!();
        }

        private void CreateEntity(DataverseMetadataCache cache, EnvironmentConfig cfg, TableMeta t)
        {
            var entityMeta = new EntityMetadata
            {
                SchemaName = t.TargetEntitySchemaName,
                DisplayName = new Label(t.SqlTableName, 1033),
                DisplayCollectionName = new Label($"{t.SqlTableName} Collection", 1033),
                Description = new Label($"Created from SQL table: {t.SqlTableName}", 1033),
                OwnershipType = OwnershipTypes.UserOwned,
                IsActivity = false
            };

            var primaryAttribute = new StringAttributeMetadata
            {
                SchemaName = $"{cfg.PublisherPrefix}_Name",
                RequiredLevel = new AttributeRequiredLevelManagedProperty(AttributeRequiredLevel.None),
                MaxLength = 100,
                Format = StringFormat.Text,
                DisplayName = new Label("Name", 1033)
            };

            var req = new CreateEntityRequest
            {
                Entity = entityMeta,
                HasActivities = false,
                HasNotes = false,
                PrimaryAttribute = primaryAttribute,
                SolutionUniqueName = cfg.SolutionUniqueName
            };

            cache.Service.Execute(req);
        }

        private void CreateAttribute(DataverseMetadataCache cache, EnvironmentConfig cfg, string logicalEntityName, AttributeMetadata attribute)
        {
            var req = new CreateAttributeRequest
            {
                EntityName = logicalEntityName,
                Attribute = attribute,
                SolutionUniqueName = cfg.SolutionUniqueName
            };
            cache.Service.Execute(req);
        }
    }
}
