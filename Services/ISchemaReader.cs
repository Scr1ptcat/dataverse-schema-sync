using Dataverse.SchemaSync.Config;
using Dataverse.SchemaSync.Models;

namespace Dataverse.SchemaSync.Services
{
    public interface ISchemaReader
    {
        Task<List<TableMeta>> ReadSchema(EnvironmentConfig cfg, string[] include, string[] exclude);
    }
}
