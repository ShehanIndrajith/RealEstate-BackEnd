using System;

namespace RealEstate.Shared.DTOs.Property
{
    public class CreatePropertyResponse
    {
        public int PropertyId { get; set; }
        public string Title { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
