using FluentValidation.TestHelper;
using Inventory.Application.Products.Commands.CreateProduct;
using Xunit;

namespace Inventory.Application.Tests.Products;

public sealed class CreateProductCommandValidatorTests
{
    private readonly CreateProductCommandValidator _validator = new();
    [Fact]
    public void Validate_WithEmptySku_HasValidationErrorForSku()
    {
        var command = new CreateProductCommand(string.Empty, "Keyboard", 10m, 5, 1);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.Sku);
    }
    [Fact]
    public void Validate_WithNegativePrice_HasValidationErrorForPrice()
    {
        var command = new CreateProductCommand("SKU-1", "Keyboard", -1m, 5, 1);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.Price);
    }
    [Fact]
    public void Validate_WithValidCommand_HasNoValidationErrors()
    {
        var command = new CreateProductCommand("SKU-1", "Keyboard", 10m, 5, 1);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
