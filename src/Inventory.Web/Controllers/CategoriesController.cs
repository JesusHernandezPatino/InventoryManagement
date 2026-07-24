using Inventory.Web.Models.Api;
using Inventory.Web.Models.ViewModels;
using Inventory.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Web.Controllers;

public sealed class CategoriesController : Controller
{
    private readonly IInventoryApiClient _apiClient;
    public CategoriesController(IInventoryApiClient apiClient)
    {
        _apiClient = apiClient;
    }
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var categories = await _apiClient.GetCategoriesAsync(cancellationToken);

            return View(categories.Items.Select(ToListItem).ToList());
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return View(new List<CategoryListItemViewModel>());
        }
    }
    public IActionResult Create() => View(new CategoryFormViewModel());
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel viewModel, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(viewModel);
        try
        {
            var payload = new CreateCategoryPayload(viewModel.Name, viewModel.Description);
            await _apiClient.CreateCategoryAsync(payload, cancellationToken);
            TempData["SuccessMessage"] = $"Categoría \"{viewModel.Name}\" creada correctamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (ApiException exception)
        {
            ModelState.AddModelError(string.Empty, ApiErrorTranslator.ToSpanish(exception.Message));

            return View(viewModel);
        }
    }
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        try
        {
            var category = await _apiClient.GetCategoryByIdAsync(id, cancellationToken);

            return View(new CategoryFormViewModel { Id = category.Id, Name = category.Name, Description = category.Description });
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return RedirectToAction(nameof(Index));
        }
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel viewModel, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(viewModel);
        try
        {
            var payload = new UpdateCategoryPayload(viewModel.Name, viewModel.Description);
            await _apiClient.UpdateCategoryAsync(id, payload, cancellationToken);
            TempData["SuccessMessage"] = $"Categoría \"{viewModel.Name}\" actualizada correctamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (ApiException exception)
        {
            ModelState.AddModelError(string.Empty, ApiErrorTranslator.ToSpanish(exception.Message));

            return View(viewModel);
        }
    }
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var category = await _apiClient.GetCategoryByIdAsync(id, cancellationToken);

            return View(ToListItem(category));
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
            await _apiClient.DeleteCategoryAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "Categoría eliminada correctamente.";
        }
        catch (ApiException exception)
        {
            // e.g. 400 if a product still references this category (see the API's ADR-6).
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);
        }

        return RedirectToAction(nameof(Index));
    }
    private static CategoryListItemViewModel ToListItem(CategoryDto category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
    };
}
