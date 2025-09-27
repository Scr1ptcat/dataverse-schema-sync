using Npgsql;
using Dataverse.SchemaSync.Config;
using Dataverse.SchemaSync.Models;
using Dataverse.SchemaSync.Util;
using System.Text.RegularExpressions;

namespace Dataverse.SchemaSync.Services
{
    public class PostgresSchemaReader : ISchemaReader
    {
        public async Task<List<TableMeta>> ReadSchema(EnvironmentConfig cfg, string[] include, string[] exclude)
        {
            const string sql = @"
SELECT
  c.table_name,
  c.column_name,
  c.data_type,
  c.character_maximum_length,
  c.numeric_precision,
  c.numeric_scale,
  c.is_nullable,
  c.udt_name
FROM information_schema.columns c
JOIN information_schema.tables t
  ON c.table_schema = t.table_schema AND c.table_name = t.table_name
WHERE c.table_schema = @schema
  AND t.table_type = 'BASE TABLE'
ORDER BY c.table_name, c.ordinal_position;";

            var tables = new Dictionary<string, TableMeta>(StringComparer.OrdinalIgnoreCase);

            using var conn = new NpgsqlConnection(cfg.SqlConnectionString);
            await conn.OpenAsync();
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("schema", cfg.SqlSchema);
            using var rdr = await cmd.ExecuteReaderAsync();

            while (await rdr.ReadAsync())
            {
                var rawTable = rdr.GetString(0);
                var rawCol = rdr.GetString(1);
                var dataType = rdr.GetString(2);
                var charMax  = rdr.IsDBNull(3) ? (int?)null : rdr.GetInt32(3);
                var precision= rdr.IsDBNull(4) ? (byte)0 : (byte)rdr.GetInt32(4);
                var scale    = rdr.IsDBNull(5) ? (byte)0 : (byte)rdr.GetInt32(5);
                var nullable = string.Equals(rdr.GetString(6), "YES", StringComparison.OrdinalIgnoreCase);
                var udtName  = rdr.GetString(7);

                if (udtName.StartsWith("_", StringComparison.Ordinal)) continue; // skip arrays

                var (canonType, maxLen) = NormalizeType(dataType, charMax);

                var tableName = Dataverse.SchemaSync.Util.Naming.StripSuffixes(rawTable, cfg.StripTableSuffixes);
                var entitySchema = $"{cfg.PublisherPrefix}_{Dataverse.SchemaSync.Util.Naming.ToValidSchemaName(tableName)}";

                if (!tables.TryGetValue(tableName, out var tm))
                {
                    tm = new TableMeta { SqlTableName = tableName, TargetEntitySchemaName = entitySchema };
                    tables[tableName] = tm;
                }

                var colName = Dataverse.SchemaSync.Util.Naming.StripPrefixes(rawCol, cfg.StripColumnPrefixes);

                tm.Columns.Add(new ColumnMeta
                {
                    TableName = tableName,
                    ColumnName = $"{cfg.PublisherPrefix}_{Dataverse.SchemaSync.Util.Naming.ToValidSchemaName(colName, max: 48)}",
                    SqlDataType = canonType,
                    MaxLength  = maxLen,
                    Precision  = precision,
                    Scale      = scale,
                    IsNullable = nullable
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

        private static (string Canon, int MaxLen) NormalizeType(string dataType, int? charMax)
        {
            switch (dataType.ToLowerInvariant())
            {
                case "boolean":                 return ("bit", 1);
                case "uuid":                    return ("uniqueidentifier", 36);
                case "smallint":                return ("smallint", 0);
                case "integer":                 return ("int", 0);
                case "bigint":                  return ("bigint", 0);
                case "numeric":                 return ("decimal", 0);
                case "money":                   return ("money", 0);
                case "real":                    return ("real", 0);
                case "double precision":        return ("float", 0);
                case "timestamp without time zone":
                case "timestamp":               return ("datetime2", 0);
                case "timestamp with time zone":return ("timestamptz", 0);
                case "date":                    return ("date", 0);
                case "time without time zone":
                case "time with time zone":     return ("time", 0);
                case "character":               return ("char", charMax ?? 1);
                case "character varying":       return (charMax is null ? "text" : "varchar", charMax ?? -1);
                case "text":                    return ("text", -1);
                case "json":
                case "jsonb":                   return ("jsonb", -1);
                case "bytea":                   return ("bytea", -1);
                default:                        return ("text", -1);
            }
        }
    }
}
