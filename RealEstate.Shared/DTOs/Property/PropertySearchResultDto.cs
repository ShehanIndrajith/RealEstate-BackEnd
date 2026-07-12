namespace RealEstate.Shared.DTOs.Property
{
    public class PropertySearchResultDto
    {
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public List<PropertyCardDto> Data { get; set; } = new();
    }
}
