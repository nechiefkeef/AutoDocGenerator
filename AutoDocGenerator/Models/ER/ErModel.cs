using Microsoft.CodeAnalysis;
using System.Collections.Generic;

namespace AutoDocGenerator.Models.ER
{
    // Этот класс описывает одну модель базы данных (один DbContext)
    public class ErModel
    {
        public string ContextName { get; set; }
        public List<ErEntity> Entities { get; set; } = new List<ErEntity>();

        // Вспомогательный словарь для быстрого поиска по символам, не сохраняется в БД
        [System.Text.Json.Serialization.JsonIgnore]
        public Dictionary<ISymbol, ErEntity> SymbolToEntityMap { get; } = new Dictionary<ISymbol, ErEntity>(SymbolEqualityComparer.Default);
    }
}