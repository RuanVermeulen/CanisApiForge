namespace Canis.Core.Structure;

public class StructureFileService
{
    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<StructureFileModel> LoadStructureAsync(string filePath)
    {
        string json = await File.ReadAllTextAsync(filePath);
        StructureFileModel? model = JsonSerializer.Deserialize<StructureFileModel>(json, SerializerOptions);

        if (model is null)
        {
            throw new InvalidOperationException($"Failed to deserialize structure file: {filePath}");
        }

        return model;
    }

    public async Task SaveStructureAsync(string filePath, StructureFileModel model)
    {
        string json = JsonSerializer.Serialize(model, SerializerOptions);
        string? directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(filePath, json);
    }
}
