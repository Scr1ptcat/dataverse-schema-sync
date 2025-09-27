namespace Dataverse.SchemaSync.Models
{
    public class ColumnMeta
    {
        public required string TableName { get; init; }
        public required string ColumnName { get; set; }
        public required string SqlDataType { get; init; }
        public int MaxLength { get; init; }      // SQL Server: bytes (-1 == MAX); Postgres: characters (-1 == unlimited)
        public byte Precision { get; init; }
        public byte Scale { get; init; }
        public bool IsNullable { get; init; }
    }
}
