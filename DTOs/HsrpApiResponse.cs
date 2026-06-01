using System.Text.Json.Serialization;

namespace HsrpFetcher.DTOs
{
    public class HsrpApiResponse
    {
        [JsonPropertyName("records")]
        public List<HsrpApiRecord> Records { get; set; } = new();
    }
}