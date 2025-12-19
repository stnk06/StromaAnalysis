using System;

namespace StromaAnalysis.ViewModels
{
    public class SaleDisplay
    {
        public long SaleID { get; set; }
        public DateTime SaleDate { get; set; }
        public string? ManagerName { get; set; }
        public string? RegionName { get; set; }
        public decimal TotalAmount { get; set; }
    }
}