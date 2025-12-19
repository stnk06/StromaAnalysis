using StromaAnalysis.Models;

namespace StromaAnalysis.ViewModels
{
    public class ProductionMetricDisplay : ProductionMetric
    {
        public string? ProductName { get; set; }
        public decimal ListPrice { get; set; }
        public decimal AvailableStock { get; set; }
    }
}