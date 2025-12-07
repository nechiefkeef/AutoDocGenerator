namespace AutoDocGenerator.Models.ER
{
    // Этот класс описывает одну связь между таблицами
    public class ErRelationship
    {
        public string TargetEntityName { get; set; }
        public string Type { get; set; } // Например, "one-to-one", "one-to-many"
    }
}