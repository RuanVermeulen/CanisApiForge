namespace Canis.Core.Services;

internal class SolutionProject
{
    public string Name { get; }
    public string Guid { get; }

    public SolutionProject(string name, string guid)
    {
        Name = name;
        Guid = guid;
    }
}
