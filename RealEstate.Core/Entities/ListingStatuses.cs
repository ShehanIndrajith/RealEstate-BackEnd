namespace RealEstate.Core.Entities
{
    // Values allowed by CHK_Properties_Status
    public static class ListingStatuses
    {
        public const string Approved        = "Approved";         // published (paid / admin-approved)
        public const string Pending         = "Pending";          // legacy: waiting for admin approval
        public const string AwaitingPayment = "AwaitingPayment";  // saved, not paid / published yet
        public const string Rejected        = "Rejected";         // rejected by an admin
        public const string ForSale         = "For Sale";
        public const string ForRent         = "For Rent";
    }

    public static class PaymentPurposes
    {
        public const string Listing = "Listing";
        public const string Package      = "Package";
        public const string Verification = "Verification";
    }

    // Values allowed by CHK_Payments_Status
    public static class PaymentStatuses
    {
        public const string Pending = "Pending";
        public const string Success = "Success";
        public const string Failed   = "Failed";
        public const string Refunded = "Refunded";
    }
}
