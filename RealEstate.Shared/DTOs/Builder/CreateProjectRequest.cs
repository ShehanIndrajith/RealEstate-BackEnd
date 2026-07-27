using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Builder
{
    public class CreateProjectRequest
    {
        [Required] public string Title { get; set; }
        [Required] public string ProjectType { get; set; }   // e.g. Apartment Complex / Housing Scheme / Commercial / Mixed-Use
        [Required] public string Status { get; set; }        // Ongoing / Completed / Upcoming
        [Required] public string Location { get; set; }

        public string? Description { get; set; }
        public decimal? PriceRangeStart { get; set; }
        public decimal? PriceRangeEnd { get; set; }
        public string? PriceNote { get; set; }
        public int? UnitsTotal { get; set; }
        public int? UnitsAvailable { get; set; }
        public bool IsFeatured { get; set; } = false;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // Project images / videos uploaded via multipart form
        public List<IFormFile>? MediaFiles { get; set; }
        // Zero-based index of the hero/cover image in MediaFiles (defaults to first)
        public int PrimaryMediaIndex { get; set; } = 0;
    }
}
