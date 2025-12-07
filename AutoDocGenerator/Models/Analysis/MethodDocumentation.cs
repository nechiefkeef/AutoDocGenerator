
using System.Collections.Generic;

namespace AutoDocGenerator.Models.Analysis
{
    public class MethodDocumentation
    {
        public string Name { get; set; }
        public string Signature { get; set; }
        public string Summary { get; set; } // Комментарий <summary>

        
        public List<ParameterDocumentation> Parameters { get; set; } = new List<ParameterDocumentation>();
        public string Returns { get; set; } // Комментарий <returns>
    }
}