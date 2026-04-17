namespace Canis.Core.Metadata;

public class EntityDefinition
{
    public string Name { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public string SchemaName { get; set; } = string.Empty;

    public string KeyPropertyName { get; set; } = string.Empty;

    public string KeyTypeName { get; set; } = string.Empty;

    public List<PropertyDefinition> Properties { get; set; } = new List<PropertyDefinition>();
}
