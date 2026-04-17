namespace Canis.Core.Structure;

public class StructureFileModel
{
    public string ProjectName { get; set; } = string.Empty;

    public List<string> SearchableEntities { get; set; } = new List<string>();

    public List<string> ExcludedEntities { get; set; } = new List<string>();

    public ReferenceStrategy ReferenceStrategy { get; set; } = ReferenceStrategy.ProjectReferences;

    public List<string> GeneratedEntities { get; set; } = new List<string>();
}
