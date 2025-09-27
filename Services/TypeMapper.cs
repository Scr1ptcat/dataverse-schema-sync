using Microsoft.Xrm.Sdk.Metadata;
using Dataverse.SchemaSync.Models;

namespace Dataverse.SchemaSync.Services
{
    public class TypeMapper
    {
        private static int CharsFromBytes(string sqlType, int bytes)
        {
            if (bytes < 0) return -1; // MAX
            bool isN = sqlType.StartsWith("n", StringComparison.OrdinalIgnoreCase);
            return isN ? bytes / 2 : bytes;
        }

        public AttributeMetadata Map(ColumnMeta col, string publisherPrefix)
        {
            string t = col.SqlDataType.ToLowerInvariant();
            var display = new Label(col.ColumnName.Substring(publisherPrefix.Length + 1), 1033);
            var required = new AttributeRequiredLevelManagedProperty(
                col.IsNullable ? AttributeRequiredLevel.None : AttributeRequiredLevel.Recommended);

            switch (t)
            {
                case "bit":
                    return new BooleanAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        DefaultValue = false,
                        OptionSet = new BooleanOptionSetMetadata(
                            new OptionMetadata(new Label("No", 1033), 0),
                            new OptionMetadata(new Label("Yes", 1033), 1))
                    };

                case "uniqueidentifier":
                    return new UniqueIdentifierAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required
                    };

                case "int":
                    return new IntegerAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        MinValue = int.MinValue,
                        MaxValue = int.MaxValue
                    };

                case "smallint":
                    return new IntegerAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        MinValue = short.MinValue,
                        MaxValue = short.MaxValue
                    };

                case "bigint":
                    return new BigIntAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required
                    };

                case "decimal":
                case "numeric":
                    return new DecimalAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        Precision = Math.Clamp(col.Scale, (byte)0, (byte)10),
                        MinValue = -1000000000m,
                        MaxValue =  1000000000m
                    };

                case "money":
                    return new MoneyAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        PrecisionSource = 1 // Use currency precision
                    };

                case "datetime":
                case "smalldatetime":
                case "datetime2":
                    return new DateTimeAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        Format = DateTimeFormat.DateAndTime
                    };

                case "timestamptz":
                    return new DateTimeAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        Format = DateTimeFormat.DateAndTime
                        // DateTimeBehavior = DateTimeBehavior.UserLocal; // if your SDK supports this
                    };

                case "date":
                    return new DateTimeAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        Format = DateTimeFormat.DateOnly
                    };

                case "float":
                case "real":
                    return new DoubleAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        Precision = 4,
                        MinValue = -1000000000d,
                        MaxValue =  1000000000d
                    };

                case "text":
                case "ntext":
                    return new MemoAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        MaxLength = 1048576
                    };

                case "jsonb":
                case "bytea":
                    return new MemoAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        MaxLength = 1048576
                    };

                case "time":
                    return new StringAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        MaxLength = 50,
                        Format = StringFormat.Text
                    };

                case "varchar":
                case "char":
                case "nvarchar":
                case "nchar":
                    int chars = CharsFromBytes(t, col.MaxLength);
                    if (chars < 0) // MAX
                        return new MemoAttributeMetadata
                        {
                            SchemaName = col.ColumnName,
                            DisplayName = display,
                            RequiredLevel = required,
                            MaxLength = 1048576
                        };

                    int maxLen = (chars > 0 && chars <= 4000) ? chars : 1000;
                    return new StringAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        MaxLength = maxLen,
                        Format = StringFormat.Text
                    };

                default:
                    return new StringAttributeMetadata
                    {
                        SchemaName = col.ColumnName,
                        DisplayName = display,
                        RequiredLevel = required,
                        MaxLength = 100
                    };
            }
        }
    }
}
