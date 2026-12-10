using System.ComponentModel.DataAnnotations;

namespace OnlineShop.Api.DTOs;

public class UpdateOrderStatusRequest
{
    [Required(ErrorMessage = "وضعیت الزامی است.")]
    public string Status { get; set; } = string.Empty;   //Delivered or Cancelled
    public string? TrackingNumber { get; set; }
}