namespace Canis.Core.Services;

public class TemplateRendererService
{
    private static readonly Assembly CoreAssembly = typeof(TemplateRendererService).Assembly;

    public async Task<string> RenderTemplateAsync(string templateName, object model)
    {
        string templateContent = await LoadEmbeddedTemplateAsync(templateName);
        Template template = Template.Parse(templateContent);

        if (template.HasErrors)
        {
            string errors = string.Join(Environment.NewLine, template.Messages);
            throw new InvalidOperationException($"Template '{templateName}' has errors: {errors}");
        }

        ScriptObject scriptObject = new ScriptObject();
        scriptObject.Import(model);

        TemplateContext context = new TemplateContext();
        context.PushGlobal(scriptObject);

        string result = await template.RenderAsync(context);
        return result;
    }

    private static async Task<string> LoadEmbeddedTemplateAsync(string templateName)
    {
        string resourceName = $"Canis.Core.Templates.{templateName}";

        using Stream? stream = CoreAssembly.GetManifestResourceStream(resourceName);

        if (stream is null)
        {
            string[] available = CoreAssembly.GetManifestResourceNames();
            string availableList = string.Join(", ", available);
            throw new InvalidOperationException(
                $"Embedded template '{resourceName}' not found. Available resources: {availableList}");
        }

        using StreamReader reader = new StreamReader(stream);
        string content = await reader.ReadToEndAsync();
        return content;
    }
}
