namespace Canis.Core.Services;

public class GenerationSummary
{
    public string ProjectName { get; set; } = string.Empty;

    public int TablesProcessed { get; set; }

    public List<string> SearchableEntities { get; set; } = new List<string>();

    public List<string> ExcludedEntities { get; set; } = new List<string>();

    public ReferenceStrategy ReferenceStrategy { get; set; } = ReferenceStrategy.ProjectReferences;

    public int FilesCreated { get; set; }

    public int FilesOverwritten { get; set; }

    public int FilesDeleted { get; set; }

    public int FilesSkipped { get; set; }
}
