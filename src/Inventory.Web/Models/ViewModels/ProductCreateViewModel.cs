using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Inventory.Web.Models.ViewModels;

public sealed class ProductCreateViewModel
{
    [Display(Name = "SKU")]
    [Required(ErrorMessage = "El SKU es obligatorio.")]
    [StringLength(50, ErrorMessage = "El SKU no puede superar los 50 caracteres.")]
    public string Sku { get; set; } = string.Empty;
    [Display(Name = "Nombre producto")]
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MinLength(3, ErrorMessage = "El nombre debe tener al menos 3 caracteres.")]
    [StringLength(200, ErrorMessage = "El nombre no puede superar los 200 caracteres.")]
    public string Name { get; set; } = string.Empty;
    [Display(Name = "Precio")]
    [Required(ErrorMessage = "El precio es obligatorio.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El precio debe ser mayor que cero.")]
    public decimal Price { get; set; }
    [Display(Name = "Stock inicial")]
    [Required(ErrorMessage = "El stock inicial es obligatorio.")]
    [Range(0, int.MaxValue, ErrorMessage = "El stock inicial no puede ser negativo.")]
    public int InitialStock { get; set; }
    [Display(Name = "Categoría")]
    [Required(ErrorMessage = "Selecciona una categoría.")]
    public int CategoryId { get; set; }
    public IEnumerable<SelectListItem> CategoryOptions { get; set; } = [];
}
