namespace RealEstate.Shared.DTOs.Property
{
    public class PropertyNearbyDto
    {
        public int NearbyID { get; set; }
        public string PlaceName { get; set; } = string.Empty;
        public string PlaceType { get; set; } = string.Empty;
        public string? Distance { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
    }
}
