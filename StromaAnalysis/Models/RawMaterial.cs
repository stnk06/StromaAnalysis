using System;

namespace StromaAnalysis.Models
{
    public class RawMaterial
    {
        public int MaterialID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
    }
}