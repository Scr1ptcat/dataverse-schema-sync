using Microsoft.Data.SqlClient;
using Dataverse.SchemaSync.Config;
using Dataverse.SchemaSync.Models;
using Dataverse.SchemaSync.Util;
using System.Text.RegularExpressions;

namespace Dataverse.SchemaSync.Services
{
    public class SqlSchemaReader : ISchemaReader
    {
        public async Task<List<TableMeta>> ReadSchema(EnvironmentConfig cfg, string[] include, string[] exclude)
        {
            var sql = @"
SELECT
  t.name AS TableName,
  c.name AS ColumnName,
  ty.name AS DataType,
  c.max_length AS MaxLength,
  c.precision AS [Precision],
  c.scale AS [Scale],
  c.is_nullable AS IsNullable
FROM sys.tables t
JOIN sys.columns c ON t.object_id = c.object_id
JOIN sys.types ty ON c.user_type_id = ty.user_type_id
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = @schema
ORDER BY t.name, c.column_id;";

            var tables = new Dictionary<string, TableMeta>(StringComparer.OrdinalIgnoreCase);

            using var conn = new SqlConnection(cfg.SqlConnectionString);
            await conn.OpenAsync();

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@schema", cfg.SqlSchema);

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                var rawTable = rdr.GetString(0);
                var rawCol = rdr.GetString(1);
                var dataType = rdr.GetString(2);
                var maxLen = (int) (short) rdr.GetValue(3); // sys.columns.max_length is smallint (bytes; -1 == MAX)
                var precision = rdr.IsDBNull(4) ? (byte)0 : rdr.GetByte(4);
                var scale = rdr.IsDBNull(5) ? (byte)0 : rdr.GetByte(5);
                var isNullable = rdr.GetBoolean(6);

                // Normalize to canonical type labels understood by TypeMapper
                var canon = dataType.ToLowerInvariant();
                if (canon is "nvarchar" or "nchar") { /* keep name; mapper will divide if needed */ }
                else if (canon == "datetime2" || canon == "smalldatetime") { canon = "datetime2"; }
                else if (canon == "uniqueidentifier") { /* as-is */ }
                // else keep SQL Server label

                var tableName = Naming.StripSuffixes(rawTable, cfg.StripTableSuffixes);
                var entitySchema = $"{cfg.PublisherPrefix}_{Naming.ToValidSchemaName(tableName)}";

                if (!tables.TryGetValue(tableName, out var tm))
                {
                    tm = new TableMeta { SqlTableName = tableName, TargetEntitySchemaName = entitySchema };
                    tables[tableName] = tm;
                }

                var colName = Naming.StripPrefixes(rawCol, cfg.StripColumnPrefixes);
                tm.Columns.Add(new ColumnMeta
                {
                    TableName = tableName,
                    ColumnName = $"{cfg.PublisherPrefix}_{Naming.ToValidSchemaName(colName, max: 48)}",
                    SqlDataType = canon,
                    MaxLength = maxLen,     // bytes for n* types; mapper handles that
                    Precision = precision,
                    Scale = scale,
                    IsNullable = isNullable
                });
            }

            var list = tables.Values.ToList();

            if (include?.Length > 0)
                list = list.Where(t => include.Any(f => IsMatch(t.SqlTableName, f))).ToList();
            if (exclude?.Length > 0)
                list = list.Where(t => !exclude.Any(f => IsMatch(t.SqlTableName, f))).ToList();

            return list;

            static bool IsMatch(string name, string filter)
            {
                if (string.Equals(name, filter, StringComparison.OrdinalIgnoreCase)) return true;
                try { return Regex.IsMatch(name, filter, RegexOptions.IgnoreCase); }
                catch { return false; }
            }
        }
    }
}
