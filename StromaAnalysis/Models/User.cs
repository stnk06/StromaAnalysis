using System;
using System.Collections.Generic;

namespace StromaAnalysis.Models
{
    public class User
    {
        public int UserID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        public List<string> Roles { get; set; } = new List<string>();
    }
}