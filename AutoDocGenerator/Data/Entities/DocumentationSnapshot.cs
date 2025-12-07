using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AutoDocGenerator.Data.Entities
{
    public class DocumentationSnapshot
    {
        [Key]
        public int Id { get; set; }
        public DateTime AnalysisDate { get; set; }

        public int AnalyzedRepositoryId { get; set; }
        public AnalyzedRepository AnalyzedRepository { get; set; }

        public ICollection<ClassDocumentationEntity> Classes { get; set; } = new List<ClassDocumentationEntity>();
        public string? ErDiagram { get; set; }
    }
}