namespace RealEstate.Core.Entities
{
    // dbo.AgentPackages — one purchased plan period for an agent
    public class AgentPackage
    {
        public int AgentPackageID { get; set; }
        public int AgentID { get; set; }
        public int PackageID { get; set; }
        public int? PaymentID { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = AgentPackageStatuses.Active;
        public DateTime CreatedAt { get; set; }

        public Agent Agent { get; set; } = null!;
        public Package Package { get; set; } = null!;
        public Payment? Payment { get; set; }
    }

    public static class AgentPackageStatuses
    {
        public const string Active   = "Active";     // current, or a renewal waiting for StartDate
        public const string Replaced = "Replaced";   // agent upgraded to a different plan
        public const string Expired  = "Expired";
    }
}
