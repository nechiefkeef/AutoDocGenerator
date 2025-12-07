using System.Collections.Generic;

namespace AutoDocGenerator.Models.ER
{
    // Этот класс описывает одну сущность (таблицу)
    public class ErEntity
    {
        public string Name { get; set; }
        public List<ErRelationship> Relationships { get; set; } = new List<ErRelationship>();
    }
}