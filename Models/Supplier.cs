using System.ComponentModel.DataAnnotations;

namespace PharmaTrack.Models;

/// <summary>A wholesaler / manufacturer that supplies medicines to the pharmacy.</summary>
public class Supplier
{
    public int SupplierId { get; set; }

    [Required(ErrorMessage = "Please enter the supplier name.")]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Supplier name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Contact person")]
    public string? ContactPerson { get; set; }

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(120)]
    public string? Email { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    public ICollection<Medicine> Medicines { get; set; } = new List<Medicine>();
}
