using Canis.Core.Services;
using Canis.Core.Structure;

namespace Canis.Cli;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 1;
        }

        string command = args[0].ToLowerInvariant();

        switch (command)
        {
            case "create":
                return await HandleCreateAsync(args);
            case "update":
                return await HandleUpdateAsync(args);
            default:
                Console.Error.WriteLine($"Unknown command: {args[0]}");
                PrintUsage();
                return 1;
        }
    }

    private static async Task<int> HandleCreateAsync(string[] args)
    {
        string? connectionString = GetArgValue(args, "--connection");
        string? projectName = GetArgValue(args, "--name");
        string? outputPath = GetArgValue(args, "--output");
        string? searchable = GetArgValue(args, "--searchable");
        string? referenceStrategyArg = GetArgValue(args, "--reference-strategy");
        string? exclude = GetArgValue(args, "--exclude");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("Error: --connection is required.");
            return 1;
        }

        if (string.IsNullOrWhiteSpace(projectName))
        {
            Console.Error.WriteLine("Error: --name is required.");
            return 1;
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            Console.Error.WriteLine("Error: --output is required.");
            return 1;
        }

        List<string> searchableEntities = ParseSearchable(searchable);
        ReferenceStrategy referenceStrategy = ParseReferenceStrategy(referenceStrategyArg);
        List<string> excludedEntities = ParseSearchable(exclude);

        GenerationService generationService = CreateGenerationService();

        try
        {
            GenerationSummary summary = await generationService.CreateAsync(connectionString, projectName, outputPath, searchableEntities, referenceStrategy, excludedEntities);
            PrintSummary(summary);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> HandleUpdateAsync(string[] args)
    {
        string? connectionString = GetArgValue(args, "--connection");
        string? solutionPath = GetArgValue(args, "--solution");
        string? searchable = GetArgValue(args, "--searchable");
        string? exclude = GetArgValue(args, "--exclude");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("Error: --connection is required.");
            return 1;
        }

        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            Console.Error.WriteLine("Error: --solution is required.");
            return 1;
        }

        GenerationService generationService = CreateGenerationService();

        try
        {
            List<string>? searchableEntities = string.IsNullOrWhiteSpace(searchable) ? null : ParseSearchable(searchable);
            List<string>? excludedEntities = string.IsNullOrWhiteSpace(exclude) ? null : ParseSearchable(exclude);
            GenerationSummary summary = await generationService.UpdateAsync(connectionString, solutionPath, searchableEntities, excludedEntities);
            PrintSummary(summary);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static GenerationService CreateGenerationService()
    {
        SchemaReaderService schemaReaderService = new SchemaReaderService();
        TemplateRendererService templateRendererService = new TemplateRendererService();
        StructureFileService structureFileService = new StructureFileService();
        FileWriterService fileWriterService = new FileWriterService();

        return new GenerationService(schemaReaderService, templateRendererService, structureFileService, fileWriterService);
    }

    private static ReferenceStrategy ParseReferenceStrategy(string? value)
    {
        if (string.Equals(value, "LocalNuGetPackages", StringComparison.OrdinalIgnoreCase))
        {
            return ReferenceStrategy.LocalNuGetPackages;
        }

        return ReferenceStrategy.ProjectReferences;
    }

    private static List<string> ParseSearchable(string? searchable)
    {
        if (string.IsNullOrWhiteSpace(searchable))
        {
            return new List<string>();
        }

        return searchable
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    private static string? GetArgValue(string[] args, string key)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static void PrintSummary(GenerationSummary summary)
    {
        Console.WriteLine();
        Console.WriteLine("Generation Summary");
        Console.WriteLine("==================");
        Console.WriteLine($"  Project              : {summary.ProjectName}");
        Console.WriteLine($"  Tables processed     : {summary.TablesProcessed}");
        Console.WriteLine($"  Reference strategy   : {summary.ReferenceStrategy}");

        if (summary.SearchableEntities.Count > 0)
        {
            Console.WriteLine($"  Searchable entities  : {string.Join(", ", summary.SearchableEntities)}");
        }

        if (summary.ExcludedEntities.Count > 0)
        {
            Console.WriteLine($"  Excluded entities    : {string.Join(", ", summary.ExcludedEntities)}");
        }

        Console.WriteLine();
        Console.WriteLine($"  Files created        : {summary.FilesCreated}");
        Console.WriteLine($"  Files overwritten    : {summary.FilesOverwritten}");
        Console.WriteLine($"  Files deleted        : {summary.FilesDeleted}");
        Console.WriteLine($"  Files skipped        : {summary.FilesSkipped}");
        Console.WriteLine();
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Canis Back End Generator CLI");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  canis create --connection <connection-string> --name <project-name> --output <output-folder> [--searchable \"Entity1,Entity2\"] [--exclude \"Entity3,Entity4\"] [--reference-strategy ProjectReferences|LocalNuGetPackages]");
        Console.WriteLine("  canis update --connection <connection-string> --solution <solution-folder> [--searchable \"Entity1,Entity2\"] [--exclude \"Entity3,Entity4\"]");
    }
}
