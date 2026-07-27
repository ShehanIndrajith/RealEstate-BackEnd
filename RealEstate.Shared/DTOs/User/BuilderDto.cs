using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RealEstate.Shared.DTOs.User
{
    public class BuilderDto
    {
        public int BuilderID { get; set; }
        public string? CompanyName { get; set; }
        public string? Description { get; set; }
        public string? Location { get; set; }
        public string? Address { get; set; }
        public string? LogoURL { get; set; }
        public int? EstablishedYear { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public string? WebsiteURL { get; set; }
        public bool IsVerified { get; set; }
        public BuilderStatsDto? Stats { get; set; }
    }
}
