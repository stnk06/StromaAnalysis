using System;

namespace StromaAnalysis.Models
{

    public class Product
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? SKU { get; set; } 
        public int? CategoryID { get; set; } 
        public decimal CostPrice { get; set; }
        public decimal ListPrice { get; set; }
    }
}