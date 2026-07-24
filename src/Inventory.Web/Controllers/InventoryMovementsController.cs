using Inventory.Web.Models.Api;
using Inventory.Web.Models.ViewModels;
using Inventory.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Web.Controllers;

[Route("Products/{productId:int}/Movements")]
public sealed class InventoryMovementsController : Controller
{
    private readonly IInventoryApiClient _apiClient;
    public InventoryMovementsController(IInventoryApiClient apiClient)
    {
        _apiClient = apiClient;
    }
    [HttpGet]
    public async Task<IActionResult> Index(int productId, CancellationToken cancellationToken)
    {
        try
        {
            var product = await _apiClient.GetProductByIdAsync(productId, cancellationToken);
            var movements = await _apiClient.GetMovementsAsync(productId, cancellationToken);
            ViewBag.Product = product;

            return View(movements.Items.Select(ToListItem).ToList());
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return RedirectToAction("Index", "Products");
        }
    }
    [HttpGet("Entrada")]
    public async Task<IActionResult> CreateIn(int productId, CancellationToken cancellationToken)
    {
        var viewModel = await BuildFormViewModelAsync(productId, cancellationToken);

        return viewModel is null ? RedirectToAction("Index", "Products") : View(viewModel);
    }
    [HttpPost("Entrada")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateIn(int productId, InventoryMovementFormViewModel viewModel, CancellationToken cancellationToken)
    {
        return await RegisterAsync(productId, viewModel, MovementType.In, nameof(CreateIn), cancellationToken);
    }
    [HttpGet("Salida")]
    public async Task<IActionResult> CreateOut(int productId, CancellationToken cancellationToken)
    {
        var viewModel = await BuildFormViewModelAsync(productId, cancellationToken);

        return viewModel is null ? RedirectToAction("Index", "Products") : View(viewModel);
    }
    [HttpPost("Salida")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOut(int productId, InventoryMovementFormViewModel viewModel, CancellationToken cancellationToken)
    {
        return await RegisterAsync(productId, viewModel, MovementType.Out, nameof(CreateOut), cancellationToken);
    }
    private async Task<InventoryMovementFormViewModel?> BuildFormViewModelAsync(int productId, CancellationToken cancellationToken)
    {
        try
        {
            var product = await _apiClient.GetProductByIdAsync(productId, cancellationToken);

            return new InventoryMovementFormViewModel { ProductId = product.Id, ProductName = product.Name, CurrentStock = product.Stock };
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return null;
        }
    }
    private async Task<IActionResult> RegisterAsync(int productId, InventoryMovementFormViewModel viewModel, MovementType movementType, string viewName, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await RepopulateProductContextAsync(productId, viewModel, cancellationToken);

            return View(viewName, viewModel);
        }
        try
        {
            var payload = new RegisterMovementPayload(movementType, viewModel.Quantity, viewModel.Reason);
            await _apiClient.RegisterMovementAsync(productId, payload, cancellationToken);
            TempData["SuccessMessage"] = movementType == MovementType.In ? "Entrada registrada correctamente." : "Salida registrada correctamente.";

            return RedirectToAction(nameof(Index), new { productId });
        }
        catch (ApiException exception)
        {
            // e.g. 409 on a concurrency conflict, or 400 on insufficient stock (see the API's ADR-4).
            ModelState.AddModelError(string.Empty, ApiErrorTranslator.ToSpanish(exception.Message));
            await RepopulateProductContextAsync(productId, viewModel, cancellationToken);

            return View(viewName, viewModel);
        }
    }
    private async Task RepopulateProductContextAsync(int productId, InventoryMovementFormViewModel viewModel, CancellationToken cancellationToken)
    {
        var product = await _apiClient.GetProductByIdAsync(productId, cancellationToken);
        viewModel.ProductName = product.Name;
        viewModel.CurrentStock = product.Stock;
    }
    private static InventoryMovementListItemViewModel ToListItem(InventoryMovementDto movement) => new()
    {
        Id = movement.Id,
        MovementType = movement.MovementType,
        Quantity = movement.Quantity,
        Reason = movement.Reason,
        CreatedAt = movement.CreatedAt,
    };
}
