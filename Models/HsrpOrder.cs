using System.ComponentModel.DataAnnotations.Schema;

namespace HsrpFetcher.Models;

public partial class HsrpOrder
{
    public int Id { get; set; }
    public string DealerName { get; set; } = null!;
    public string DealerCode { get; set; } = null!;
    public string ChassisNo { get; set; } = null!;
    public string VehicleRegNo { get; set; } = null!;
    public DateOnly OrderCreationDate { get; set; }
    public DateTime FetchedAt { get; set; }
}