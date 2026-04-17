using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Canis.Core.Metadata;
using Canis.Core.Services;
using Canis.Core.Structure;
using Canis.Desktop.Models;

namespace Canis.Desktop.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly SchemaReaderService _schemaReaderService;
    private readonly TemplateRendererService _templateRendererService;
    private readonly StructureFileService _structureFileService;
    private readonly FileWriterService _fileWriterService;
    private readonly GenerationService _generationService;

    private bool _isUpdateMode;
    private string _solutionPath = string.Empty;

    [ObservableProperty]
    private string _connectionString = string.Empty;

    [ObservableProperty]
    private string _projectName = string.Empty;

    [ObservableProperty]
    private string _outputPath = string.Empty;

    [ObservableProperty]
    private bool _isSetupVisible = true;

    [ObservableProperty]
    private bool _isEntitySelectionVisible;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private ReferenceStrategy _selectedReferenceStrategy = ReferenceStrategy.ProjectReferences;

    [ObservableProperty]
    private bool _isSummaryVisible;

    [ObservableProperty]
    private string _summaryText = string.Empty;

    public ReferenceStrategy[] ReferenceStrategies { get; } = Enum.GetValues<ReferenceStrategy>();

    public ObservableCollection<TableSelectionModel> Tables { get; } = new ObservableCollection<TableSelectionModel>();

    public MainWindowViewModel()
    {
        _schemaReaderService = new SchemaReaderService();
        _templateRendererService = new TemplateRendererService();
        _structureFileService = new StructureFileService();
        _fileWriterService = new FileWriterService();
        _generationService = new GenerationService(_schemaReaderService, _templateRendererService, _structureFileService, _fileWriterService);
    }

    [RelayCommand]
    private async Task CreateNewProjectAsync()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            SetError("Connection String is required.");
            return;
        }

        if (string.IsNullOrWhiteSpace(ProjectName))
        {
            SetError("Project Name is required.");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputPath))
        {
            SetError("Output Folder is required.");
            return;
        }

        _isUpdateMode = false;
        await LoadTablesAsync(new System.Collections.Generic.List<string>(), new System.Collections.Generic.List<string>());
    }

    [RelayCommand]
    private async Task OpenExistingProjectAsync()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            SetError("Connection String is required.");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputPath))
        {
            SetError("Solution Folder is required.");
            return;
        }

        _isUpdateMode = true;
        _solutionPath = OutputPath;

        try
        {
            string structurePath = System.IO.Path.Combine(_solutionPath, "structure.json");
            StructureFileModel structure = await _structureFileService.LoadStructureAsync(structurePath);
            ProjectName = structure.ProjectName;
            SelectedReferenceStrategy = structure.ReferenceStrategy;
            await LoadTablesAsync(structure.SearchableEntities, structure.ExcludedEntities);
        }
        catch (Exception ex)
        {
            SetError($"Failed to load project: {ex.Message}");
        }
    }

    private async Task LoadTablesAsync(System.Collections.Generic.List<string> searchableEntities, System.Collections.Generic.List<string> excludedEntities)
    {
        IsBusy = true;
        BusyMessage = "Reading database schema...";
        ClearStatus();

        try
        {
            System.Collections.Generic.List<EntityDefinition> entities = await _schemaReaderService.ReadSchemaAsync(ConnectionString);

            Tables.Clear();
            foreach (EntityDefinition entity in entities)
            {
                bool isSearchable = searchableEntities.Contains(entity.Name);
                bool isExcluded = excludedEntities.Contains(entity.Name);
                Tables.Add(new TableSelectionModel(entity.Name, isSearchable, isExcluded));
            }

            IsSetupVisible = false;
            IsSummaryVisible = false;
            IsEntitySelectionVisible = true;
        }
        catch (Exception ex)
        {
            SetError($"Failed to read database schema: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task GenerateAsync()
    {
        IsBusy = true;
        BusyMessage = "Generating...";
        ClearStatus();

        try
        {
            System.Collections.Generic.List<string> searchableEntities = Tables
                .Where(t => t.IsSearchable)
                .Select(t => t.TableName)
                .ToList();

            System.Collections.Generic.List<string> excludedEntities = Tables
                .Where(t => t.IsExcluded)
                .Select(t => t.TableName)
                .ToList();

            GenerationSummary summary;
            if (_isUpdateMode)
            {
                summary = await _generationService.UpdateAsync(ConnectionString, _solutionPath, searchableEntities, excludedEntities);
            }
            else
            {
                summary = await _generationService.CreateAsync(ConnectionString, ProjectName, OutputPath, searchableEntities, SelectedReferenceStrategy, excludedEntities);
            }

            HasError = false;
            StatusMessage = "Generation completed successfully.";
            SummaryText = BuildSummaryText(summary);
            IsEntitySelectionVisible = false;
            IsSummaryVisible = true;
        }
        catch (Exception ex)
        {
            SetError($"Generation failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private void BackToSetup()
    {
        IsEntitySelectionVisible = false;
        IsSummaryVisible = false;
        IsSetupVisible = true;
        Tables.Clear();
        ClearStatus();
    }

    private static string BuildSummaryText(GenerationSummary summary)
    {
        string searchable = summary.SearchableEntities.Count > 0
            ? string.Join(", ", summary.SearchableEntities)
            : "none";
        string excluded = summary.ExcludedEntities.Count > 0
            ? string.Join(", ", summary.ExcludedEntities)
            : "none";

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Project:           {summary.ProjectName}");
        sb.AppendLine($"Tables processed:  {summary.TablesProcessed}");
        sb.AppendLine($"Searchable:        {searchable}");
        sb.AppendLine($"Excluded:          {excluded}");
        sb.AppendLine($"Reference style:   {summary.ReferenceStrategy}");
        sb.AppendLine();
        sb.AppendLine($"Files created:     {summary.FilesCreated}");
        sb.AppendLine($"Files overwritten: {summary.FilesOverwritten}");
        sb.AppendLine($"Files deleted:     {summary.FilesDeleted}");
        sb.AppendLine($"Files skipped:     {summary.FilesSkipped}");
        return sb.ToString().TrimEnd();
    }

    private void SetError(string message)
    {
        HasError = true;
        StatusMessage = message;
    }

    private void ClearStatus()
    {
        HasError = false;
        StatusMessage = string.Empty;
    }
}
