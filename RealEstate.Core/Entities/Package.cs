namespace RealEstate.Core.Entities
{
    // dbo.Packages — "Single Listing" (PackageType = Listing) and the Silver / Gold / Platinum plans
    public class Package
    {
        public int PackageID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string PackageType { get; set; } = PackageTypes.Plan;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string Currency { get; set; } = "LKR";
        public int DurationDays { get; set; } = 30;
        public int ListingDurationDays { get; set; } = 30;
        public int? MaxListings { get; set; }            // null = unlimited
        public int MaxFeaturedListings { get; set; }
        public string? Benefits { get; set; }            // one benefit per line
        public bool IsPopular { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public ICollection<AgentPackage> AgentPackages { get; set; } = new List<AgentPackage>();
    }

    public static class PackageTypes
    {
        public const string Listing = "Listing";
        public const string Plan         = "Plan";
        public const string Verification = "Verification";   // paid "Verified Builder" review
    }
}
