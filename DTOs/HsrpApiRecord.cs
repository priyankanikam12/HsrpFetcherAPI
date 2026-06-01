using System.Text.Json.Serialization;

namespace HsrpFetcher.DTOs
{
    public class HsrpApiRecord
    {
        [JsonPropertyName("dealerName")]
        public string DealerName { get; set; } = string.Empty;

        [JsonPropertyName("dealerCode")]
        public string DealerCode { get; set; } = string.Empty;

        [JsonPropertyName("chassisNo")]
        public string ChassisNo { get; set; } = string.Empty;

        [JsonPropertyName("vehicleRegNo")]
        public string VehicleRegNo { get; set; } = string.Empty;

        [JsonPropertyName("orderCreationDate")]
        public string OrderCreationDate { get; set; } = string.Empty;
    }
}