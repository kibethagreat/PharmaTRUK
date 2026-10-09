using System.ComponentModel.DataAnnotations;

namespace PharmaTrack.Models;

/// <summary>A therapeutic category, e.g. "Antibiotics". One category has many medicines.</summary>
public class Category
{
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please enter a category name.")]
    [StringLength(80, MinimumLength = 2)]
    [Display(Name = "Category name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    // Navigation property (collection side of the one-to-many relationship)
    public ICollection<Medicine> Medicines { get; set; } = new List<Medicine>();
}
