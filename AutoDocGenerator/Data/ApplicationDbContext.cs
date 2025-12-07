using AutoDocGenerator.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoDocGenerator.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<AnalyzedRepository> Repositories { get; set; }
        public DbSet<DocumentationSnapshot> Snapshots { get; set; }
        public DbSet<ClassDocumentationEntity> Classes { get; set; }
        public DbSet<MethodDocumentationEntity> Methods { get; set; }
    }
}