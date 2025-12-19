using System;

namespace StromaAnalysis.Models
{
    public class SaleItem
    {
        public long SaleItemID { get; set; }
        public long SaleID { get; set; }
        public long MetricID { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
    }
}