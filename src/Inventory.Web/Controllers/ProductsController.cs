using Inventory.Web.Models.Api;
using Inventory.Web.Models.ViewModels;
using Inventory.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Inventory.Web.Controllers;

public sealed class ProductsController : Controller
{
    private readonly IInventoryApiClient _apiClient;
    public ProductsController(IInventoryApiClient apiClient)
    {
        _apiClient = apiClient;
    }
    public async Task<IActionResult> Index(int? categoryId, CancellationToken cancellationToken)
    {
        try
        {
            var products = await _apiClient.GetProductsAsync(categoryId, cancellationToken: cancellationToken);
            var categories = await _apiClient.GetCategoriesAsync(cancellationToken);
            ViewBag.Categories = categories.Items;
            ViewBag.SelectedCategoryId = categoryId;

            return View(products.Items.Select(ToListItem).ToList());
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return View(new List<ProductListItemViewModel>());
        }
    }
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = new ProductCreateViewModel { CategoryOptions = await BuildCategoryOptionsAsync(cancellationToken) };

        return View(viewModel);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductCreateViewModel viewModel, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            viewModel.CategoryOptions = await BuildCategoryOptionsAsync(cancellationToken);

            return View(viewModel);
        }
        try
        {
            var payload = new CreateProductPayload(viewModel.Sku, viewModel.Name, viewModel.Price, viewModel.InitialStock, viewModel.CategoryId);
            await _apiClient.CreateProductAsync(payload, cancellationToken);
            TempData["SuccessMessage"] = $"Producto \"{viewModel.Name}\" creado correctamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (ApiException exception)
        {
            ModelState.AddModelError(string.Empty, ApiErrorTranslator.ToSpanish(exception.Message));
            viewModel.CategoryOptions = await BuildCategoryOptionsAsync(cancellationToken);

            return View(viewModel);
        }
    }
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        try
        {
            var product = await _apiClient.GetProductByIdAsync(id, cancellationToken);
            var viewModel = new ProductEditViewModel
            {
                Id = product.Id,
                Sku = product.Sku,
                CurrentStock = product.Stock,
                Name = product.Name,
                Price = product.Price,
                CategoryId = product.CategoryId,
                CategoryOptions = await BuildCategoryOptionsAsync(cancellationToken, product.CategoryId),
            };

            return View(viewModel);
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return RedirectToAction(nameof(Index));
        }
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductEditViewModel viewModel, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            viewModel.CategoryOptions = await BuildCategoryOptionsAsync(cancellationToken, viewModel.CategoryId);

            return View(viewModel);
        }
        try
        {
            var payload = new UpdateProductPayload(viewModel.Name, viewModel.Price, viewModel.CategoryId);
            await _apiClient.UpdateProductAsync(id, payload, cancellationToken);
            TempData["SuccessMessage"] = $"Producto \"{viewModel.Name}\" actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (ApiException exception)
        {
            ModelState.AddModelError(string.Empty, ApiErrorTranslator.ToSpanish(exception.Message));
            viewModel.CategoryOptions = await BuildCategoryOptionsAsync(cancellationToken, viewModel.CategoryId);

            return View(viewModel);
        }
    }
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var product = await _apiClient.GetProductByIdAsync(id, cancellationToken);

            return View(ToListItem(product));
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return RedirectToAction(nameof(Index));
        }
    }
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _apiClient.DeleteProductAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "Producto eliminado correctamente.";
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);
        }

        return RedirectToAction(nameof(Index));
    }
    private async Task<IEnumerable<SelectListItem>> BuildCategoryOptionsAsync(CancellationToken cancellationToken, int? selectedCategoryId = null)
    {
        var categories = await _apiClient.GetCategoriesAsync(cancellationToken);

        return categories.Items.Select(category => new SelectListItem(category.Name, category.Id.ToString())
        {
            Selected = category.Id == selectedCategoryId,
        });
    }
    private static ProductListItemViewModel ToListItem(ProductDto product) => new()
    {
        Id = product.Id,
        Sku = product.Sku,
        Name = product.Name,
        Price = product.Price,
        Stock = product.Stock,
        CategoryName = product.CategoryName,
    };
}
