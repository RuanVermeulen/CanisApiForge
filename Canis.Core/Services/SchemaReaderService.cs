namespace Canis.Core.Services;

public class SchemaReaderService
{
    public async Task<List<EntityDefinition>> ReadSchemaAsync(string connectionString)
    {
        List<EntityDefinition> entities = new List<EntityDefinition>();

        using SqlConnection connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        List<(string Schema, string Table)> tableNames = await ReadTableNamesAsync(connection);
        Dictionary<string, List<string>> primaryKeys = await ReadPrimaryKeysAsync(connection);
        HashSet<string> foreignKeyColumns = await ReadForeignKeyColumnsAsync(connection);

        foreach ((string schemaName, string tableName) in tableNames)
        {
            List<string> keyColumns = primaryKeys.ContainsKey(tableName)
                ? primaryKeys[tableName]
                : new List<string>();

            if (keyColumns.Count != 1)
            {
                continue;
            }

            EntityDefinition entity = await ReadEntityAsync(connection, schemaName, tableName, keyColumns[0], foreignKeyColumns);
            entities.Add(entity);
        }

        return entities;
    }

    private static async Task<List<(string Schema, string Table)>> ReadTableNamesAsync(SqlConnection connection)
    {
        List<(string Schema, string Table)> tableNames = new List<(string Schema, string Table)>();

        string query = @"
            SELECT TABLE_SCHEMA, TABLE_NAME
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_TYPE = 'BASE TABLE'
            ORDER BY TABLE_NAME";

        using SqlCommand command = new SqlCommand(query, connection);
        using SqlDataReader reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            string schemaName = reader.GetString(0);
            string tableName = reader.GetString(1);
            tableNames.Add((schemaName, tableName));
        }

        return tableNames;
    }

    private static async Task<Dictionary<string, List<string>>> ReadPrimaryKeysAsync(SqlConnection connection)
    {
        Dictionary<string, List<string>> primaryKeys = new Dictionary<string, List<string>>();

        string query = @"
            SELECT
                ku.TABLE_NAME,
                ku.COLUMN_NAME
            FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS AS tc
            INNER JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE AS ku
                ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                AND tc.TABLE_NAME = ku.TABLE_NAME
            WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
            ORDER BY ku.TABLE_NAME, ku.ORDINAL_POSITION";

        using SqlCommand command = new SqlCommand(query, connection);
        using SqlDataReader reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            string tableName = reader.GetString(0);
            string columnName = reader.GetString(1);

            if (!primaryKeys.ContainsKey(tableName))
            {
                primaryKeys[tableName] = new List<string>();
            }

            primaryKeys[tableName].Add(columnName);
        }

        return primaryKeys;
    }

    private static async Task<HashSet<string>> ReadForeignKeyColumnsAsync(SqlConnection connection)
    {
        HashSet<string> foreignKeyColumns = new HashSet<string>();

        string query = @"
            SELECT
                ku.TABLE_NAME,
                ku.COLUMN_NAME
            FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS AS tc
            INNER JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE AS ku
                ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                AND tc.TABLE_NAME = ku.TABLE_NAME
            WHERE tc.CONSTRAINT_TYPE = 'FOREIGN KEY'";

        using SqlCommand command = new SqlCommand(query, connection);
        using SqlDataReader reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            string tableName = reader.GetString(0);
            string columnName = reader.GetString(1);
            foreignKeyColumns.Add($"{tableName}.{columnName}");
        }

        return foreignKeyColumns;
    }

    private static async Task<EntityDefinition> ReadEntityAsync(
        SqlConnection connection,
        string schemaName,
        string tableName,
        string keyColumnName,
        HashSet<string> foreignKeyColumns)
    {
        EntityDefinition entity = new EntityDefinition
        {
            Name = tableName,
            TableName = tableName,
            SchemaName = schemaName
        };

        List<PropertyDefinition> properties = new List<PropertyDefinition>();

        string query = @"
            SELECT
                COLUMN_NAME,
                DATA_TYPE,
                IS_NULLABLE
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = @SchemaName AND TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION";

        using SqlCommand command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@SchemaName", schemaName);
        command.Parameters.AddWithValue("@TableName", tableName);

        using SqlDataReader reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            string columnName = reader.GetString(0);
            string dataType = reader.GetString(1);
            bool isNullable = reader.GetString(2) == "YES";
            bool isKey = columnName == keyColumnName;
            bool isForeignKey = foreignKeyColumns.Contains($"{tableName}.{columnName}");
            string csharpType = MapSqlTypeToCSharpType(dataType);

            PropertyDefinition property = new PropertyDefinition
            {
                Name = columnName,
                TypeName = csharpType,
                IsNullable = isNullable,
                IsKey = isKey,
                IsForeignKey = isForeignKey,
                IsString = IsStringType(dataType),
                IsBoolean = IsBooleanType(dataType),
                IsDateTime = IsDateTimeType(dataType)
            };

            properties.Add(property);

            if (isKey)
            {
                entity.KeyPropertyName = columnName;
                entity.KeyTypeName = csharpType;
            }
        }

        entity.Properties = properties;
        return entity;
    }

    private static string MapSqlTypeToCSharpType(string sqlType)
    {
        return sqlType.ToLowerInvariant() switch
        {
            "int" => "int",
            "bigint" => "long",
            "smallint" => "short",
            "tinyint" => "byte",
            "bit" => "bool",
            "decimal" or "numeric" => "decimal",
            "money" or "smallmoney" => "decimal",
            "float" => "double",
            "real" => "float",
            "datetime" or "datetime2" or "smalldatetime" => "DateTime",
            "date" => "DateTime",
            "time" => "TimeSpan",
            "datetimeoffset" => "DateTimeOffset",
            "char" or "nchar" or "varchar" or "nvarchar" or "text" or "ntext" => "string",
            "uniqueidentifier" => "Guid",
            "varbinary" or "binary" or "image" => "byte[]",
            _ => "string"
        };
    }

    private static bool IsStringType(string sqlType)
    {
        return sqlType.ToLowerInvariant() switch
        {
            "char" or "nchar" or "varchar" or "nvarchar" or "text" or "ntext" => true,
            _ => false
        };
    }

    private static bool IsBooleanType(string sqlType)
    {
        return sqlType.ToLowerInvariant() == "bit";
    }

    private static bool IsDateTimeType(string sqlType)
    {
        return sqlType.ToLowerInvariant() switch
        {
            "datetime" or "datetime2" or "smalldatetime" or "date" => true,
            _ => false
        };
    }
}
