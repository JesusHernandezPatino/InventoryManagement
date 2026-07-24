using System.ComponentModel.DataAnnotations;

namespace Inventory.Web.Models.ViewModels;

public sealed class CategoryFormViewModel
{
    public int Id { get; set; }
    [Display(Name = "Nombre")]
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MinLength(3, ErrorMessage = "El nombre debe tener al menos 3 caracteres.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string Name { get; set; } = string.Empty;
    [Display(Name = "Descripción")]
    [MinLength(3, ErrorMessage = "La descripción debe tener al menos 3 caracteres.")]
    [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    public string? Description { get; set; }
}
