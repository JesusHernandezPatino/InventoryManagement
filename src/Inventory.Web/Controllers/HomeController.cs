using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Inventory.Web.Models;
using Inventory.Web.Models.ViewModels;
using Inventory.Web.Services;

namespace Inventory.Web.Controllers;

public class HomeController : Controller
{
    private const int LowStockThreshold = 10;
    // 100 is the API's own maximum accepted page size (GetProductsQueryValidator);
    // "stock bajo" and "valor de inventario" are computed only over this sample.
    private const int DashboardProductSampleSize = 100;
    private readonly IInventoryApiClient _apiClient;
    public HomeController(IInventoryApiClient apiClient)
    {
        _apiClient = apiClient;
    }
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var products = await _apiClient.GetProductsAsync(categoryId: null, pageSize: DashboardProductSampleSize, cancellationToken: cancellationToken);
            var categories = await _apiClient.GetCategoriesAsync(cancellationToken);
            var viewModel = new DashboardViewModel
            {
                TotalProducts = products.TotalCount,
                TotalCategories = categories.TotalCount,
                LowStockCount = products.Items.Count(product => product.Stock < LowStockThreshold),
                TotalInventoryValue = products.Items.Sum(product => product.Price * product.Stock),
            };

            return View(viewModel);
        }
        catch (ApiException exception)
        {
            TempData["ErrorMessage"] = ApiErrorTranslator.ToSpanish(exception.Message);

            return View(new DashboardViewModel());
        }
    }
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
