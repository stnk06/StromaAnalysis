using System;

namespace StromaAnalysis.Models
{
    public class Sale
    {
        public long SaleID { get; set; }
        public int ManagerID { get; set; }
        public int RegionID { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal TotalAmount { get; set; }
    }
}