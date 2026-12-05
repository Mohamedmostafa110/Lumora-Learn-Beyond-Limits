using System;
using System.Collections.Generic;
using System.Text;

namespace Lumora.Core.DTOs.Admin
{
  

    public class PlatformUserListItemDto
    {
        public string UserRecordId { get; set; } = string.Empty;
        public string? IdentityUserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty; 
        public string Affiliation { get; set; } = string.Empty;
        public DateTime? RegistrationDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class AdminUserFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? Role { get; set; }
        public string? Status { get; set; }
    }
}
