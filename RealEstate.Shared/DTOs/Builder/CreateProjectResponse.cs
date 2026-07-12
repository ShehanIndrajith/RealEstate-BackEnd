using System;

namespace RealEstate.Shared.DTOs.Builder
{
    public class CreateProjectResponse
    {
        public int ProjectId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
