using AutoDocGenerator.Models.Analysis;
using AutoDocGenerator.Models.ER;
using System.Text;

namespace AutoDocGenerator.Services
{
    public class MermaidGeneratorService
    {
        public string GenerateClassDiagram(ClassDocumentation classDoc)
        {
            var sb = new StringBuilder();
            sb.AppendLine("classDiagram");

            if (!string.IsNullOrEmpty(classDoc.BaseClassName))
            {
                sb.AppendLine($"    {classDoc.BaseClassName} <|-- {classDoc.Name}");
            }

            sb.AppendLine($"    class {classDoc.Name} {{");
            foreach (var prop in classDoc.Properties)
            {
                sb.AppendLine($"        {prop}");
            }
            foreach (var method in classDoc.Methods)
            {
                var formattedSignature = method.Signature.Replace('<', '~').Replace('>', '~');
                sb.AppendLine($"        + {formattedSignature}");
            }
            sb.AppendLine("    }");
            return sb.ToString();
        }

        public string GenerateErDiagram(ErModel erModel)
        {
            if (!erModel.Entities.Any())
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            sb.AppendLine("erDiagram");  
            foreach (var entity in erModel.Entities)
            {
                sb.AppendLine($"    {entity.Name} {{}}");
            }
            foreach (var entity in erModel.Entities)
            {
                foreach (var rel in entity.Relationships)
                {
                    string connection = rel.Type == "one-to-many" ? "}o--||" : "||--|{"; 
                    sb.AppendLine($"    {entity.Name} {connection} {rel.TargetEntityName} : \" \"");
                }
            }
            return sb.ToString();
        }
    }
}