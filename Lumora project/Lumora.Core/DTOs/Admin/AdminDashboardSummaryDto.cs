using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Core.DTOs.Admin
{
    public class AdminDashboardSummaryDto
    {
        public int TotalLearners { get; set; }
        public int NewLearnersThisMonth { get; set; }
        public double LearnersGrowthPercentage { get; set; }
        public int LiveCurriculaCount { get; set; }
        public int TracksCount { get; set; }
        public int VerifiableCertsCount { get; set; }
        public int PendingQaQueueCount { get; set; }
    }
    public class MonthlyGrowthPointDto
    {
        public string MonthLabel { get; set; } = string.Empty;
        public int ActiveLearners { get; set; }
        public int IssuedCertificates { get; set; }
    }
    public class RoleDistributionItemDto
    {
        public string RoleName { get; set; } = string.Empty;
        public int Count { get; set; }
        public double Percentage { get; set; }
    }
    public class GovernanceAuditLogItemDto
    {
        public string EventId { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string TargetResource { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
