using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using RealEstate.Core.Entities;
using RealEstate.Core.Services;
using RealEstate.Infrastructure.Services;
using RealEstate.Shared.DTOs.Property;
using System;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Property
{
    [ApiController]
    [Route("api/properties")]
    public class PropertyController : ControllerBase
    {
        private readonly IPropertyService _propertyService;
        public PropertyController(IPropertyService propertyService)
        {
            _propertyService = propertyService;
        }

        [HttpPost]
        [Authorize(Roles = "Agent")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> AddProperty([FromForm] CreatePropertyRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)
                           ?? User.FindFirst("sub");

            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                var result = await _propertyService.AddPropertyAsync(request, userId);
                return CreatedAtAction(nameof(GetPropertyById), new { propertyId = result.PropertyId }, new
                {
                    message = "Property created successfully and is pending approval",
                    data = result
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllProperties()
        {
            var properties = await _propertyService.GetAllPropertiesAsync();

            if (properties == null || !properties.Any())
            {
                // Always include `data` so the client can safely read res.data as an array
                return Ok(new
                {
                    message = "No properties found",
                    data = properties ?? new List<PropertyCardDto>()
                });
            }

            return Ok(new
            {
                message = "Properties retrieved successfully",
                data = properties
            });
        }

        [HttpGet("listing-type/{listingType}")]
        public async Task<IActionResult> GetPropertiesByListingType(string listingType)
        {
            if (string.IsNullOrWhiteSpace(listingType))
            {
                return BadRequest(new { message = "ListingType is required" });
            }

            var properties = await _propertyService.GetPropertiesByListingTypeAsync(listingType);

            if (properties == null || !properties.Any())
            {
                return Ok(new
                {
                    message = "No properties found",
                    data = properties
                });
            }

            return Ok(new
            {
                message = "Properties retrieved successfully",
                data = properties
            });
        }

        [HttpGet("property-type/{propertyType}")]
        public async Task<IActionResult> GetPropertiesByPropertyType(string propertyType)
        {
            if (string.IsNullOrWhiteSpace(propertyType))
            {
                return BadRequest(new { message = "PropertyType is required" });
            }

            var properties = await _propertyService.GetPropertiesByPropertyTypeAsync(propertyType);

            if (properties == null || !properties.Any())
            {
                return Ok(new
                {
                    message = "No properties found",
                    data = properties
                });
            }

            return Ok(new
            {
                message = "Properties retrieved successfully",
                data = properties
            });
        }

        [HttpGet("city/{city}")]
        public async Task<IActionResult> GetPropertiesByCity(string city)
        {
            if (string.IsNullOrWhiteSpace(city))
            {
                return BadRequest(new { message = "City is required" });
            }

            var properties = await _propertyService.GetPropertiesByCityAsync(city);

            if (properties == null || !properties.Any())
            {
                return Ok(new
                {
                    message = "No properties found",
                    data = properties
                });
            }

            return Ok(new
            {
                message = "Properties retrieved successfully",
                data = properties
            });
        }

        [HttpGet("featured")]
        public async Task<ActionResult<List<PropertyCardDto>>> GetFeaturedProperties()
        {
            var result = await _propertyService.GetAllFeaturedPropertiesAsync();
            return Ok(result);
        }

        [HttpGet("agent/{agentId:int}")]
        public async Task<IActionResult> GetActivePropertiesByAgentId(int agentId)
        {
            if (agentId <= 0)
            {
                return BadRequest(new { message = "AgentID must be greater than zero" });
            }

            var properties = await _propertyService.GetAllActivePropertiesbyAgentID(agentId);

            if (properties == null || !properties.Any())
            {
                return Ok(new
                {
                    message = "No properties found",
                    data = properties
                });
            }

            return Ok(new
            {
                message = "Properties retrieved successfully",
                data = properties
            });
        }

        [HttpGet("{propertyId:int}")]
        public async Task<IActionResult> GetPropertyById(int propertyId)
        {
            if (propertyId <= 0)
            {
                return BadRequest(new { message = "PropertyID must be greater than zero" });
            }

            var property = await _propertyService.GetPropertyDetailsByIdAsync(propertyId);
            if (property == null)
            {
                return NotFound(new { message = "Property not found" });
            }

            return Ok(new
            {
                message = "Property retrieved successfully",
                data = property
            });
        }

        [HttpDelete("{propertyId:int}")]
        [Authorize(Roles = "Agent")]
        public async Task<IActionResult> DeactivateProperty(int propertyId)
        {
            if (propertyId <= 0)
            {
                return BadRequest(new { message = "PropertyID must be greater than zero" });
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                var updated = await _propertyService.DeactivatePropertyAsync(propertyId, userId);
                if (!updated)
                {
                    return NotFound(new { message = "Property not found" });
                }

                return Ok(new { message = "Property deactivated successfully" });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpGet("top-cities")]
        public async Task<IActionResult> GetTopCities()
        {
            var cities = await _propertyService.GetTopCitiesAsync(5);

            if (cities == null || !cities.Any())
            {
                return Ok(new
                {
                    message = "No cities found",
                    data = cities
                });
            }

            return Ok(new
            {
                message = "Top cities retrieved successfully",
                data = cities
            });
        }

        [HttpGet("{propertyId:int}/media")]
        [Produces("application/json")]
        public async Task<ActionResult<List<PropertyMedia>>> GetPropertyMedia(int propertyId)
        {
            var result = await _propertyService.GetAllMediaByPropertyIdAsync(propertyId);

            // Optional: return 404 if there are no media items for that property
            if (result == null || result.Count == 0)
                return NotFound(new { message = "No media found for the given PropertyID." });

            return Ok(result);
        }

        [HttpGet("{propertyId:int}/description-features")]
        [Produces("application/json")]
        public async Task<ActionResult<PropertyDescriptionDto>> GetDescriptionAndFeatures(int propertyId)
        {
            var result = await _propertyService.GetPropertyDescriptionWithFeaturesAsync(propertyId);

            if (result == null)
                return NotFound(new { message = "Property not found for the given PropertyID." });

            return Ok(result);
        }

        [HttpGet("{propertyId:int}/amenity-ids")]
        [Produces("application/json")]
        public async Task<ActionResult<List<int>>> GetAmenityIds(int propertyId)
        {
            var ids = await _propertyService.GetAmenityIdsByPropertyIdAsync(propertyId);
            return Ok(ids ?? new List<int>());
        }

        [HttpGet("{propertyId:int}/nearby-places")]
        [Produces("application/json")]
        public async Task<ActionResult<List<PropertyNearbyDto>>> GetNearbyPlaces(int propertyId)
        {
            var places = await _propertyService.GetNearbyPlacesByPropertyIdAsync(propertyId);
            return Ok(places ?? new List<PropertyNearbyDto>());
        }

        [HttpGet("search")]
        public async Task<IActionResult> SearchProperties([FromQuery] PropertySearchParams searchParams)
        {
            var result = await _propertyService.SearchPropertiesAsync(searchParams);
            return Ok(new
            {
                message = result.TotalCount > 0 ? "Properties retrieved successfully" : "No properties match your search",
                data    = result
            });
        }

        [HttpPut("{propertyId:int}")]
        [Authorize(Roles = "Agent")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UpdateProperty(
            int propertyId,
            [FromForm] UpdatePropertyRequest request)
        {
            if (propertyId <= 0)
                return BadRequest(new { message = "PropertyID must be greater than zero" });

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                await _propertyService.UpdatePropertyAsync(propertyId, request, userId);

                var updated = await _propertyService.GetPropertyDetailsByIdAsync(propertyId);
                return Ok(new { message = "Property updated successfully", data = updated });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{propertyId:int}/inquiries")]
        public async Task<IActionResult> SubmitInquiry(
            int propertyId,
            [FromBody] SubmitPropertyInquiryRequest request)
        {
            if (propertyId <= 0)
                return BadRequest(new { message = "PropertyID must be greater than zero" });

            try
            {
                var inquiry = await _propertyService.SubmitInquiryAsync(propertyId, request);
                return CreatedAtAction(
                    nameof(GetPropertyById),
                    new { propertyId },
                    new { message = "Inquiry submitted successfully", data = inquiry });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
