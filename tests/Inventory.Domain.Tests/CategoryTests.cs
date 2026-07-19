using FluentAssertions;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using Xunit;

namespace Inventory.Domain.Tests;

public sealed class CategoryTests
{
    [Fact]
    public void Create_WithValidName_SetsName()
    {
        var category = Category.Create("Electronics", "Devices and gadgets");
        category.Name.Should().Be("Electronics");
    }
    [Fact]
    public void Create_WithEmptyName_ThrowsDomainException()
    {
        var action = () => Category.Create(string.Empty, null);
        action.Should().Throw<DomainException>();
    }
    [Fact]
    public void UpdateDetails_WithValidName_UpdatesName()
    {
        var category = Category.Create("Electronics", null);
        category.UpdateDetails("Home Appliances", "Updated description");
        category.Name.Should().Be("Home Appliances");
    }
    [Fact]
    public void UpdateDetails_WithEmptyName_ThrowsDomainException()
    {
        var category = Category.Create("Electronics", null);
        var action = () => category.UpdateDetails(string.Empty, null);
        action.Should().Throw<DomainException>();
    }
}
