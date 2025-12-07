using System.ComponentModel.DataAnnotations;

namespace AutoDocGenerator.Data.Entities
{
    public class MethodDocumentationEntity
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string Signature { get; set; }
        public string Summary { get; set; }
        public string? Returns { get; set; }

        public int ClassDocumentationEntityId { get; set; }
        public ClassDocumentationEntity ClassDocumentationEntity { get; set; }
    }
}