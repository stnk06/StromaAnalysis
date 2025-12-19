using StromaAnalysis.Models;
using System;

namespace StromaAnalysis.ViewModels
{
    public class MaterialCostDisplay : MaterialCost
    {
        public string MaterialName { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
    }
}