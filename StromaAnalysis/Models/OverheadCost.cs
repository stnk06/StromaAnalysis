using System;

namespace StromaAnalysis.Models
{
    public class OverheadCost
    {
        public long OverheadID { get; set; }
        public string CostType { get; set; } = string.Empty;
        public DateTime CostDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string? Notes { get; set; }
    }
}