namespace AutoDocGenerator.Models
{
    // Универсальная модель, которая не зависит ни от GitHub, ни от GitLab
    public class UnifiedRepository
    {
        public string FullName { get; set; }
        public string Name { get; set; }
        public string Owner { get; set; }
        public string CloneUrl { get; set; }
        public string Provider { get; set; } // "GitHub" или "GitLab"
    }
}