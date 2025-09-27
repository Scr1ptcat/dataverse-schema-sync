namespace Dataverse.SchemaSync.Models
{
    public class TableMeta
    {
        public required string SqlTableName { get; init; }
        public required string TargetEntitySchemaName { get; init; } // e.g., eam_MyTable
        public List<ColumnMeta> Columns { get; } = new();
    }
}
