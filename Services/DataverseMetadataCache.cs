using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Dataverse.SchemaSync.Config;

namespace Dataverse.SchemaSync.Services
{
    public class DataverseMetadataCache
    {
        public ServiceClient Service { get; private set; } = default!;
        private readonly Dictionary<string, EntityMetadata> _entities = new(StringComparer.OrdinalIgnoreCase);

        public async Task Initialize(EnvironmentConfig cfg)
        {
            Service = new ServiceClient(cfg.DataverseConnectionString);
        }

        public EntityMetadata? TryGetEntity(string logicalName) =>
            _entities.TryGetValue(logicalName, out var emd) ? emd : null;

        public EntityMetadata GetEntity(string logicalName)
        {
            if (!_entities.TryGetValue(logicalName, out var emd))
            {
                var req = new RetrieveEntityRequest
                {
                    LogicalName = logicalName,
                    EntityFilters = EntityFilters.Attributes
                };
                var resp = (RetrieveEntityResponse)Service.Execute(req);
                emd = resp.EntityMetadata;
                _entities[logicalName] = emd;
            }
            return emd;
        }

        public bool AttributeExists(string logicalEntityName, string schemaName)
        {
            var emd = GetEntity(logicalEntityName);
            return emd.Attributes.Any(a => a.SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase));
        }

        public bool EntityExists(string logicalEntityName)
        {
            try { GetEntity(logicalEntityName); return true; }
            catch { return false; }
        }
    }
}
