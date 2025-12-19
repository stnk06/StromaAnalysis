using System;

namespace StromaAnalysis.Models
{

    public class ProductionMetric
    {
        public long MetricID { get; set; }
        public int ProductID { get; set; }
        public DateTime MetricDate { get; set; }
        public decimal PlanAmount { get; set; }
        public decimal ActualAmount { get; set; }
        public decimal DefectAmount { get; set; }
        public string? Notes { get; set; }
    }
}