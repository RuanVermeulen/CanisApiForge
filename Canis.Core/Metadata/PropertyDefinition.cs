namespace Canis.Core.Metadata;

public class PropertyDefinition
{
    public string Name { get; set; } = string.Empty;

    public string TypeName { get; set; } = string.Empty;

    public bool IsNullable { get; set; }

    public bool IsKey { get; set; }

    public bool IsForeignKey { get; set; }

    public bool IsString { get; set; }

    public bool IsBoolean { get; set; }

    public bool IsDateTime { get; set; }
}
