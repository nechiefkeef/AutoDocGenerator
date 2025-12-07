
namespace AutoDocGenerator.Models.Analysis;

public class ClassDocumentation
{
    public string Name { get; set; }
    public List<MethodDocumentation> Methods { get; set; } = new();
    public List<string> Properties { get; set; } = new List<string>();
    public string BaseClassName { get; set; }

}

