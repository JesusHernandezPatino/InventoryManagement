using FluentAssertions;
using Inventory.Web.Services;

namespace Inventory.Web.Tests.Services;

public sealed class ApiErrorTranslatorTests
{
    [Fact]
    public void ToSpanish_NotFoundMessage_TranslatesEntityAndKey()
    {
        var result = ApiErrorTranslator.ToSpanish("Product with key '5' was not found.");
        result.Should().Be("No se encontró el producto con clave '5'.");
    }
    [Fact]
    public void ToSpanish_ConcurrencyConflictMessage_TranslatesEntityAndKey()
    {
        var result = ApiErrorTranslator.ToSpanish("Product with key '5' was modified by another process. Please retry.");
        result.Should().Be("El producto con clave '5' fue modificado por otro proceso. Intenta de nuevo.");
    }
    [Fact]
    public void ToSpanish_InsufficientStockMessage_TranslatesWithNumbers()
    {
        var result = ApiErrorTranslator.ToSpanish("Product 1 has insufficient stock. Available: 10, requested: 999.");
        result.Should().Be("El producto 1 no tiene stock suficiente. Disponible: 10, solicitado: 999.");
    }
    [Fact]
    public void ToSpanish_CategoryHasProductsMessage_TranslatesWithCategoryName()
    {
        var result = ApiErrorTranslator.ToSpanish("Category 'Electronics' cannot be deleted because it has associated products.");
        result.Should().Be("La categoría 'Electronics' no se puede eliminar porque tiene productos asociados.");
    }
    [Fact]
    public void ToSpanish_ProductHasMovementsMessage_TranslatesWithSku()
    {
        var result = ApiErrorTranslator.ToSpanish("Product 'SKU-001' cannot be deleted because it has associated inventory movements.");
        result.Should().Be("El producto 'SKU-001' no se puede eliminar porque tiene movimientos de inventario asociados.");
    }
    [Fact]
    public void ToSpanish_UnrecognizedMessage_ReturnsOriginalUnchanged()
    {
        var result = ApiErrorTranslator.ToSpanish("Some future error message not yet mapped.");
        result.Should().Be("Some future error message not yet mapped.");
    }
}
