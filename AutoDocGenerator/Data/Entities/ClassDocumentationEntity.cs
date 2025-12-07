using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AutoDocGenerator.Data.Entities
{
    public class ClassDocumentationEntity
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }

        public int DocumentationSnapshotId { get; set; }
        public DocumentationSnapshot DocumentationSnapshot { get; set; }

        public ICollection<MethodDocumentationEntity> Methods { get; set; } = new List<MethodDocumentationEntity>();

        public string MermaidDiagram { get; set; }
    }
}