using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AutoDocGenerator.Data.Entities
{
    public class AnalyzedRepository
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string Owner { get; set; }
        public string Url { get; set; }
        public ICollection<DocumentationSnapshot> Snapshots { get; set; } = new List<DocumentationSnapshot>();
    }
}