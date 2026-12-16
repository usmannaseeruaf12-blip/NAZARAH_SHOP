using System.ComponentModel.DataAnnotations;

namespace NAZARAH_SHOP.Models;

public class Notification
{
    public int Id { get; set; }

    public int? UserId { get; set; }
    public User? User { get; set; }

    public bool ForAdmin { get; set; }

    [Required]
    [StringLength(30)]
    public string Type { get; set; } = "Cart";

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Message { get; set; } = string.Empty;

    [StringLength(250)]
    public string? TargetUrl { get; set; }

    [StringLength(40)]
    public string? OrderNumber { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}