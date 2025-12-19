using System;

namespace StromaAnalysis.Models
{
    public class MaterialCost
    {
        public long CostID { get; set; }
        public int MaterialID { get; set; }
        public DateTime CostDate { get; set; }
        public decimal CostPerUnit { get; set; }
        public string? Notes { get; set; }
    }
}