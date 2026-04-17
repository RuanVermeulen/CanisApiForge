namespace Canis.Core.Services;

public class GenerationService
{
    private readonly SchemaReaderService _schemaReaderService;
    private readonly TemplateRendererService _templateRendererService;
    private readonly StructureFileService _structureFileService;
    private readonly FileWriterService _fileWriterService;

    public GenerationService(
        SchemaReaderService schemaReaderService,
        TemplateRendererService templateRendererService,
        StructureFileService structureFileService,
        FileWriterService fileWriterService)
    {
        _schemaReaderService = schemaReaderService;
        _templateRendererService = templateRendererService;
        _structureFileService = structureFileService;
        _fileWriterService = fileWriterService;
    }

    public async Task<GenerationSummary> CreateAsync(string connectionString, string projectName, string outputPath, List<string> searchableEntities, ReferenceStrategy referenceStrategy = ReferenceStrategy.ProjectReferences, List<string>? excludedEntities = null)
    {
        _fileWriterService.ResetCounters();

        List<EntityDefinition> entities = await _schemaReaderService.ReadSchemaAsync(connectionString);

        List<string> excluded = excludedEntities ?? new List<string>();
        entities = entities.Where(e => !excluded.Contains(e.Name)).ToList();

        _fileWriterService.CreateDirectoryStructure(outputPath, projectName);

        await GenerateInfrastructureFilesAsync(projectName, outputPath, referenceStrategy, connectionString);
        await GenerateSolutionFileAsync(projectName, outputPath);
        await GenerateProjectLevelFilesAsync(entities, projectName, outputPath);
        await GeneratePerEntityFilesAsync(entities, projectName, outputPath, searchableEntities);

        if (referenceStrategy == ReferenceStrategy.LocalNuGetPackages)
        {
            await PackLocalProjectsAsync(projectName, outputPath);
        }

        StructureFileModel structure = new StructureFileModel
        {
            ProjectName = projectName,
            SearchableEntities = searchableEntities,
            ExcludedEntities = excluded,
            ReferenceStrategy = referenceStrategy,
            GeneratedEntities = entities.Select(e => e.Name).ToList()
        };

        string structurePath = Path.Combine(outputPath, GenerationConstants.FileNames.StructureJson);
        await _structureFileService.SaveStructureAsync(structurePath, structure);

        return new GenerationSummary
        {
            ProjectName = projectName,
            TablesProcessed = entities.Count,
            SearchableEntities = searchableEntities,
            ExcludedEntities = excluded,
            ReferenceStrategy = referenceStrategy,
            FilesCreated = _fileWriterService.FilesCreated,
            FilesOverwritten = _fileWriterService.FilesOverwritten,
            FilesDeleted = _fileWriterService.FilesDeleted,
            FilesSkipped = _fileWriterService.FilesSkipped
        };
    }

    public async Task<GenerationSummary> UpdateAsync(string connectionString, string solutionPath, List<string>? searchableEntities = null, List<string>? excludedEntities = null)
    {
        _fileWriterService.ResetCounters();

        string structurePath = Path.Combine(solutionPath, GenerationConstants.FileNames.StructureJson);
        StructureFileModel structure = await _structureFileService.LoadStructureAsync(structurePath);

        List<string> previousSearchableEntities = new List<string>(structure.SearchableEntities);

        if (searchableEntities is not null)
        {
            structure.SearchableEntities = searchableEntities;
        }

        if (excludedEntities is not null)
        {
            structure.ExcludedEntities = excludedEntities;
        }

        List<EntityDefinition> entities = await _schemaReaderService.ReadSchemaAsync(connectionString);

        entities = entities.Where(e => !structure.ExcludedEntities.Contains(e.Name)).ToList();

        List<string> newEntityNames = entities.Select(e => e.Name).ToList();

        List<string> removedEntities = structure.GeneratedEntities
            .Where(name => !newEntityNames.Contains(name))
            .ToList();

        List<string> noLongerSearchable = previousSearchableEntities
            .Where(name => newEntityNames.Contains(name))
            .Where(name => !structure.SearchableEntities.Contains(name))
            .ToList();

        DeleteRemovedEntityFiles(solutionPath, structure.ProjectName, removedEntities, previousSearchableEntities);
        DeleteRemovedSearchFiles(solutionPath, structure.ProjectName, noLongerSearchable);

        _fileWriterService.CreateDirectoryStructure(solutionPath, structure.ProjectName);

        await GenerateInfrastructureFilesAsync(structure.ProjectName, solutionPath, structure.ReferenceStrategy, connectionString);
        await GenerateProjectLevelFilesAsync(entities, structure.ProjectName, solutionPath);
        await GeneratePerEntityFilesAsync(entities, structure.ProjectName, solutionPath, structure.SearchableEntities);

        if (structure.ReferenceStrategy == ReferenceStrategy.LocalNuGetPackages)
        {
            await PackLocalProjectsAsync(structure.ProjectName, solutionPath);
        }

        structure.GeneratedEntities = newEntityNames;
        await _structureFileService.SaveStructureAsync(structurePath, structure);

        return new GenerationSummary
        {
            ProjectName = structure.ProjectName,
            TablesProcessed = entities.Count,
            SearchableEntities = structure.SearchableEntities,
            ExcludedEntities = structure.ExcludedEntities,
            ReferenceStrategy = structure.ReferenceStrategy,
            FilesCreated = _fileWriterService.FilesCreated,
            FilesOverwritten = _fileWriterService.FilesOverwritten,
            FilesDeleted = _fileWriterService.FilesDeleted,
            FilesSkipped = _fileWriterService.FilesSkipped
        };
    }

    private async Task GenerateInfrastructureFilesAsync(string projectName, string outputPath, ReferenceStrategy referenceStrategy, string connectionString)
    {
        string srcPath = Path.Combine(outputPath, GenerationConstants.Folders.Src);
        bool isLocalNuGet = referenceStrategy == ReferenceStrategy.LocalNuGetPackages;
        object model = new { ProjectName = projectName, IsLocalNuget = isLocalNuGet, ConnectionString = connectionString };

        if (isLocalNuGet)
        {
            Directory.CreateDirectory(Path.Combine(outputPath, GenerationConstants.Folders.LocalPackages));

            await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.NuGetConfig, model,
                Path.Combine(outputPath, GenerationConstants.FileNames.NuGetConfig));

            await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.PackLocal, model,
                Path.Combine(outputPath, GenerationConstants.FileNames.PackLocalScript));
        }

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.CsprojData, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Data}", $"{projectName}.{GenerationConstants.Layers.Data}.csproj"));

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.CsprojDomain, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", $"{projectName}.{GenerationConstants.Layers.Domain}.csproj"));

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.CsprojContracts, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", $"{projectName}.{GenerationConstants.Layers.Contracts}.csproj"));

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.CsprojRepository, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Repository}", $"{projectName}.{GenerationConstants.Layers.Repository}.csproj"));

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.CsprojServices, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Services}", $"{projectName}.{GenerationConstants.Layers.Services}.csproj"));

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.CsprojApi, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", $"{projectName}.{GenerationConstants.Layers.Api}.csproj"));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.GlobalUsingsData, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Data}", GenerationConstants.FileNames.GlobalUsings));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.GlobalUsingsDomain, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.FileNames.GlobalUsings));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.GlobalUsingsContracts, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.FileNames.GlobalUsings));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.GlobalUsingsRepository, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Repository}", GenerationConstants.FileNames.GlobalUsings));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.GlobalUsingsServices, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Services}", GenerationConstants.FileNames.GlobalUsings));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.GlobalUsingsApi, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", GenerationConstants.FileNames.GlobalUsings));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.Program, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", GenerationConstants.FileNames.Program));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.AppSettings, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", GenerationConstants.FileNames.AppSettings));
    }

    private async Task GenerateSolutionFileAsync(string projectName, string outputPath)
    {
        string solutionContent = BuildSolutionFileContent(projectName);
        string solutionPath = Path.Combine(outputPath, $"{projectName}.sln");
        await _fileWriterService.WriteGeneratedFileAsync(solutionPath, solutionContent);

        // Delete the VS user options file so the startup project order from the .sln takes effect
        string suoPath = Path.Combine(outputPath, ".vs", projectName, "v17", ".suo");
        if (File.Exists(suoPath))
        {
            File.Delete(suoPath);
        }
    }

    private async Task GenerateProjectLevelFilesAsync(List<EntityDefinition> entities, string projectName, string outputPath)
    {
        string srcPath = Path.Combine(outputPath, GenerationConstants.Folders.Src);
        object model = new { ProjectName = projectName, Entities = entities };

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.DbContext, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Data}", GenerationConstants.Folders.Context, $"{projectName}DbContext.generated.cs"));

        await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.DbContextBase, new { ProjectName = projectName },
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Data}", GenerationConstants.Folders.Context, $"{projectName}DbContext.cs"));

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.PaginatedResult, new { ProjectName = projectName },
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Dtos, "PaginatedResult.generated.cs"));

        await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.ServiceRegistration, model,
            Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", GenerationConstants.Folders.DependencyInjection, "ServiceRegistration.generated.cs"));
    }

    private async Task GeneratePerEntityFilesAsync(List<EntityDefinition> entities, string projectName, string outputPath, List<string> searchableEntities)
    {
        string srcPath = Path.Combine(outputPath, GenerationConstants.Folders.Src);

        foreach (EntityDefinition entity in entities)
        {
            bool isSearchable = searchableEntities.Contains(entity.Name);
            object model = new { ProjectName = projectName, Entity = entity, IsSearchable = isSearchable };

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.Entity, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Data}", GenerationConstants.Folders.Entities, $"{entity.Name}.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.Dto, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Dtos, $"{entity.Name}Dto.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.IEntityRepository, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Interfaces, $"I{entity.Name}Repository.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.IEntityService, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Interfaces, $"I{entity.Name}Service.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.CreateRequest, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Requests, $"Create{entity.Name}Request.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.UpdateRequest, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Requests, $"Update{entity.Name}Request.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.Response, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Responses, $"{entity.Name}Response.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.Repository, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Repository}", GenerationConstants.Folders.Implementations, $"{entity.Name}Repository.generated.cs"));

            await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.RepositoryBase, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Repository}", GenerationConstants.Folders.Implementations, $"{entity.Name}Repository.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.EntityMapper, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Mappings, $"{entity.Name}Mapper.generated.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.Service, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Services}", GenerationConstants.Folders.Implementations, $"{entity.Name}Service.generated.cs"));

            await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.ServiceBase, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Services}", GenerationConstants.Folders.Implementations, $"{entity.Name}Service.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.Controller, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", GenerationConstants.Folders.Controllers, $"{entity.Name}Controller.generated.cs"));

            await WriteBaseFileFromTemplateAsync(GenerationConstants.Templates.ControllerBase, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", GenerationConstants.Folders.Controllers, $"{entity.Name}Controller.cs"));

            await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.ContractMapper, model,
                Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Mappings, $"{entity.Name}ContractMapper.generated.cs"));

            if (isSearchable)
            {
                await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.SearchCriteria, model,
                    Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Dtos, $"Search{entity.Name}Criteria.generated.cs"));

                await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.SearchRequest, model,
                    Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Requests, $"Search{entity.Name}Request.generated.cs"));

                await WriteGeneratedFileFromTemplateAsync(GenerationConstants.Templates.SearchResponse, model,
                    Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Responses, $"Search{entity.Name}Response.generated.cs"));
            }
        }
    }

    private void DeleteRemovedEntityFiles(string outputPath, string projectName, List<string> removedEntities, List<string> previousSearchableEntities)
    {
        string srcPath = Path.Combine(outputPath, GenerationConstants.Folders.Src);

        foreach (string entityName in removedEntities)
        {
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Data}", GenerationConstants.Folders.Entities, $"{entityName}.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Dtos, $"{entityName}Dto.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Interfaces, $"I{entityName}Repository.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Interfaces, $"I{entityName}Service.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Mappings, $"{entityName}Mapper.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Requests, $"Create{entityName}Request.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Requests, $"Update{entityName}Request.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Responses, $"{entityName}Response.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Mappings, $"{entityName}ContractMapper.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Repository}", GenerationConstants.Folders.Implementations, $"{entityName}Repository.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Services}", GenerationConstants.Folders.Implementations, $"{entityName}Service.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Api}", GenerationConstants.Folders.Controllers, $"{entityName}Controller.generated.cs"));

            if (previousSearchableEntities.Contains(entityName))
            {
                DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Dtos, $"Search{entityName}Criteria.generated.cs"));
                DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Requests, $"Search{entityName}Request.generated.cs"));
                DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Responses, $"Search{entityName}Response.generated.cs"));
            }
        }
    }

    private void DeleteRemovedSearchFiles(string outputPath, string projectName, List<string> noLongerSearchable)
    {
        string srcPath = Path.Combine(outputPath, GenerationConstants.Folders.Src);

        foreach (string entityName in noLongerSearchable)
        {
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Domain}", GenerationConstants.Folders.Dtos, $"Search{entityName}Criteria.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Requests, $"Search{entityName}Request.generated.cs"));
            DeleteFileIfExists(Path.Combine(srcPath, $"{projectName}.{GenerationConstants.Layers.Contracts}", GenerationConstants.Folders.Responses, $"Search{entityName}Response.generated.cs"));
        }
    }

    private void DeleteFileIfExists(string filePath)
    {
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            _fileWriterService.IncrementDeleted();
        }
    }

    private async Task WriteGeneratedFileFromTemplateAsync(string templateName, object model, string filePath)
    {
        string content = await _templateRendererService.RenderTemplateAsync(templateName, model);
        await _fileWriterService.WriteGeneratedFileAsync(filePath, content);
    }

    private async Task WriteBaseFileFromTemplateAsync(string templateName, object model, string filePath)
    {
        string content = await _templateRendererService.RenderTemplateAsync(templateName, model);
        await _fileWriterService.WriteBaseFileAsync(filePath, content);
    }

    private async Task PackLocalProjectsAsync(string projectName, string outputPath)
    {
        string srcPath = Path.Combine(outputPath, GenerationConstants.Folders.Src);
        string packagesPath = Path.Combine(outputPath, GenerationConstants.Folders.LocalPackages);
        string nugetConfigPath = Path.Combine(outputPath, GenerationConstants.FileNames.NuGetConfig);

        // Clear stale .nupkg files so previously packed versions are not served by the local feed
        foreach (string nupkg in Directory.GetFiles(packagesPath, "*.nupkg"))
        {
            File.Delete(nupkg);
        }

        // Order matters: Data first, then Domain (depends on Data), then Contracts (depends on Domain)
        string[] projectsToPack =
        [
            $"{projectName}.{GenerationConstants.Layers.Data}",
            $"{projectName}.{GenerationConstants.Layers.Domain}",
            $"{projectName}.{GenerationConstants.Layers.Contracts}"
        ];

        foreach (string proj in projectsToPack)
        {
            string csprojPath = Path.Combine(srcPath, proj, $"{proj}.csproj");
            await RunDotnetRestoreAsync(csprojPath, nugetConfigPath, outputPath);
            await RunDotnetPackAsync(csprojPath, packagesPath, outputPath);
        }
    }

    private static async Task RunDotnetRestoreAsync(string csprojPath, string nugetConfigPath, string workingDirectory)
    {
        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("restore");
        psi.ArgumentList.Add(csprojPath);
        psi.ArgumentList.Add("--configfile");
        psi.ArgumentList.Add(nugetConfigPath);

        (int exitCode, string output) = await RunProcessAsync(psi);

        if (exitCode != 0)
        {
            throw new InvalidOperationException(
                $"dotnet restore failed for \"{csprojPath}\" (exit {exitCode}):{Environment.NewLine}{output}");
        }
    }

    private static async Task RunDotnetPackAsync(string csprojPath, string packagesPath, string workingDirectory)
    {
        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("pack");
        psi.ArgumentList.Add(csprojPath);
        psi.ArgumentList.Add("--no-restore");
        psi.ArgumentList.Add("--configuration");
        psi.ArgumentList.Add("Release");
        psi.ArgumentList.Add("-o");
        psi.ArgumentList.Add(packagesPath);

        (int exitCode, string output) = await RunProcessAsync(psi);

        if (exitCode != 0)
        {
            throw new InvalidOperationException(
                $"dotnet pack failed for \"{csprojPath}\" (exit {exitCode}):{Environment.NewLine}{output}");
        }
    }

    private static async Task<(int ExitCode, string Output)> RunProcessAsync(ProcessStartInfo psi)
    {
        using Process process = new Process { StartInfo = psi };
        process.Start();

        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        await Task.WhenAll(stdoutTask, stderrTask, process.WaitForExitAsync());

        string combined = (stdoutTask.Result + stderrTask.Result).Trim();
        return (process.ExitCode, combined);
    }

    private static string BuildSolutionFileContent(string projectName)
    {
        string csharpProjectTypeGuid = "FAE04EC0-301F-11D3-BF4B-00C04F79EFBC";

        List<SolutionProject> projects = new List<SolutionProject>
        {
            new SolutionProject($"{projectName}.{GenerationConstants.Layers.Api}", "A1B2C3D4-0006-0006-0006-000000000006"),
            new SolutionProject($"{projectName}.{GenerationConstants.Layers.Data}", "A1B2C3D4-0001-0001-0001-000000000001"),
            new SolutionProject($"{projectName}.{GenerationConstants.Layers.Domain}", "A1B2C3D4-0002-0002-0002-000000000002"),
            new SolutionProject($"{projectName}.{GenerationConstants.Layers.Contracts}", "A1B2C3D4-0003-0003-0003-000000000003"),
            new SolutionProject($"{projectName}.{GenerationConstants.Layers.Repository}", "A1B2C3D4-0004-0004-0004-000000000004"),
            new SolutionProject($"{projectName}.{GenerationConstants.Layers.Services}", "A1B2C3D4-0005-0005-0005-000000000005")
        };

        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        builder.AppendLine("Microsoft Visual Studio Solution File, Format Version 12.00");
        builder.AppendLine("# Visual Studio Version 17");
        builder.AppendLine("VisualStudioVersion = 17.0.31903.59");
        builder.AppendLine("MinimumVisualStudioVersion = 10.0.40219.1");

        foreach (SolutionProject project in projects)
        {
            builder.AppendLine($"Project(\"{{{csharpProjectTypeGuid}}}\") = \"{project.Name}\", \"src\\{project.Name}\\{project.Name}.csproj\", \"{{{project.Guid}}}\"");
            builder.AppendLine("EndProject");
        }

        builder.AppendLine("Global");
        builder.AppendLine("\tGlobalSection(SolutionConfigurationPlatforms) = preSolution");
        builder.AppendLine("\t\tDebug|Any CPU = Debug|Any CPU");
        builder.AppendLine("\t\tRelease|Any CPU = Release|Any CPU");
        builder.AppendLine("\tEndGlobalSection");
        builder.AppendLine("\tGlobalSection(SolutionProperties) = preSolution");
        builder.AppendLine("\t\tHideSolutionNode = FALSE");
        builder.AppendLine("\tEndGlobalSection");
        builder.AppendLine("\tGlobalSection(ProjectConfigurationPlatforms) = postSolution");

        foreach (SolutionProject project in projects)
        {
            builder.AppendLine($"\t\t{{{project.Guid}}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU");
            builder.AppendLine($"\t\t{{{project.Guid}}}.Debug|Any CPU.Build.0 = Debug|Any CPU");
            builder.AppendLine($"\t\t{{{project.Guid}}}.Release|Any CPU.ActiveCfg = Release|Any CPU");
            builder.AppendLine($"\t\t{{{project.Guid}}}.Release|Any CPU.Build.0 = Release|Any CPU");
        }

        builder.AppendLine("\tEndGlobalSection");
        builder.AppendLine("EndGlobal");

        return builder.ToString();
    }
}
