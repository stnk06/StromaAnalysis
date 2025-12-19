using System;

namespace StromaAnalysis.Models
{

    public class Manager
    {
        public int ManagerID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime? HireDate { get; set; }
        public string? Phone { get; set; } 
    }
}