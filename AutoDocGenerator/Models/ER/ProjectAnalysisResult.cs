using AutoDocGenerator.Models.Analysis;

using AutoDocGenerator.Models.Analysis;
using System.Collections.Generic;

namespace AutoDocGenerator.Models.ER
{
    // Этот класс будет контейнером для ВСЕХ результатов анализа
    public class ProjectAnalysisResult
    {
        public List<ClassDocumentation> ClassDocumentations { get; set; } = new List<ClassDocumentation>();
        public List<ErModel> ErModels { get; set; } = new List<ErModel>();
    }
}