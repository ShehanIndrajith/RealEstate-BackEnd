using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RealEstate.Shared.DTOs.User
{
    public class UserDetailsDto
    {
        public int UserID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string WhatsAppNumber { get; set; }
        public string Role { get; set; }
        public bool IsVerified { get; set; }
        public string? ProfilePictureURL { get; set; }

        public AgentDto? Agent { get; set; }
        public BuilderDto? Builder { get; set; }
    }
}
