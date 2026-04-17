namespace Canis.Core.Services;

public class FileWriterService
{
    public int FilesCreated { get; private set; }

    public int FilesOverwritten { get; private set; }

    public int FilesDeleted { get; private set; }

    public int FilesSkipped { get; private set; }

    public void ResetCounters()
    {
        FilesCreated = 0;
        FilesOverwritten = 0;
        FilesDeleted = 0;
        FilesSkipped = 0;
    }

    public void IncrementDeleted()
    {
        FilesDeleted++;
    }

    public async Task WriteGeneratedFileAsync(string filePath, string content)
    {
        bool exists = File.Exists(filePath);
        EnsureDirectoryExists(filePath);
        await File.WriteAllTextAsync(filePath, NormalizeContent(content));

        if (exists)
        {
            FilesOverwritten++;
        }
        else
        {
            FilesCreated++;
        }
    }

    public async Task WriteBaseFileAsync(string filePath, string content)
    {
        if (File.Exists(filePath))
        {
            FilesSkipped++;
            return;
        }

        EnsureDirectoryExists(filePath);
        await File.WriteAllTextAsync(filePath, NormalizeContent(content));
        FilesCreated++;
    }

    private static string NormalizeContent(string content)
    {
        string[] lines = content.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = lines[i].TrimEnd('\r').TrimEnd();
        }

        int lastNonEmpty = lines.Length - 1;
        while (lastNonEmpty > 0 && string.IsNullOrEmpty(lines[lastNonEmpty]))
        {
            lastNonEmpty--;
        }

        return string.Join("\n", lines, 0, lastNonEmpty + 1) + "\n";
    }

    public void CreateDirectoryStructure(string outputPath, string projectName)
    {
        string srcPath = Path.Combine(outputPath, "src");

        Directory.CreateDirectory(Path.Combine(outputPath, "nuget-packages"));

        string[] projectSuffixes = new string[]
        {
            "Data",
            "Domain",
            "Contracts",
            "Repository",
            "Services",
            "Api"
        };

        foreach (string suffix in projectSuffixes)
        {
            string projectPath = Path.Combine(srcPath, $"{projectName}.{suffix}");
            Directory.CreateDirectory(projectPath);
        }

        CreateDataFolders(srcPath, projectName);
        CreateDomainFolders(srcPath, projectName);
        CreateContractsFolders(srcPath, projectName);
        CreateRepositoryFolders(srcPath, projectName);
        CreateServicesFolders(srcPath, projectName);
        CreateApiFolders(srcPath, projectName);
    }

    private static void CreateDataFolders(string srcPath, string projectName)
    {
        string basePath = Path.Combine(srcPath, $"{projectName}.Data");
        Directory.CreateDirectory(Path.Combine(basePath, "Context"));
        Directory.CreateDirectory(Path.Combine(basePath, "Entities"));
    }

    private static void CreateDomainFolders(string srcPath, string projectName)
    {
        string basePath = Path.Combine(srcPath, $"{projectName}.Domain");
        Directory.CreateDirectory(Path.Combine(basePath, "DTOs"));
        Directory.CreateDirectory(Path.Combine(basePath, "Interfaces"));
        Directory.CreateDirectory(Path.Combine(basePath, "Mappings"));
        Directory.CreateDirectory(Path.Combine(basePath, "Enums"));
    }

    private static void CreateContractsFolders(string srcPath, string projectName)
    {
        string basePath = Path.Combine(srcPath, $"{projectName}.Contracts");
        Directory.CreateDirectory(Path.Combine(basePath, "Requests"));
        Directory.CreateDirectory(Path.Combine(basePath, "Responses"));
        Directory.CreateDirectory(Path.Combine(basePath, "Mappings"));
    }

    private static void CreateRepositoryFolders(string srcPath, string projectName)
    {
        string basePath = Path.Combine(srcPath, $"{projectName}.Repository");
        Directory.CreateDirectory(Path.Combine(basePath, "Implementations"));
    }

    private static void CreateServicesFolders(string srcPath, string projectName)
    {
        string basePath = Path.Combine(srcPath, $"{projectName}.Services");
        Directory.CreateDirectory(Path.Combine(basePath, "Implementations"));
    }

    private static void CreateApiFolders(string srcPath, string projectName)
    {
        string basePath = Path.Combine(srcPath, $"{projectName}.Api");
        Directory.CreateDirectory(Path.Combine(basePath, "Controllers"));
        Directory.CreateDirectory(Path.Combine(basePath, "DependencyInjection"));
        Directory.CreateDirectory(Path.Combine(basePath, "Mappings"));
    }

    private static void EnsureDirectoryExists(string filePath)
    {
        string? directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
