using FluentAssertions;
using Inventory.Application.Abstractions;
using Inventory.Application.Categories.Commands.DeleteCategory;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using NSubstitute;
using Xunit;

namespace Inventory.Application.Tests.Categories;

public sealed class DeleteCategoryCommandHandlerTests
{
    private readonly ICategoryWriteRepository _categoryWriteRepository = Substitute.For<ICategoryWriteRepository>();
    private readonly IProductReadRepository _productReadRepository = Substitute.For<IProductReadRepository>();
    private readonly DeleteCategoryCommandHandler _handler;
    public DeleteCategoryCommandHandlerTests()
    {
        _handler = new DeleteCategoryCommandHandler(_categoryWriteRepository, _productReadRepository);
    }
    [Fact]
    public async Task Handle_WithNoAssociatedProducts_DeletesCategory()
    {
        var category = Category.Reconstitute(1, "Electronics", null, DateTime.UtcNow);
        _categoryWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(category);
        _productReadRepository.ExistsForCategoryAsync(1, Arg.Any<CancellationToken>()).Returns(false);
        await _handler.Handle(new DeleteCategoryCommand(1), CancellationToken.None);
        await _categoryWriteRepository.Received(1).DeleteAsync(1, Arg.Any<CancellationToken>());
    }
    [Fact]
    public async Task Handle_WithAssociatedProducts_ThrowsDomainExceptionAndDoesNotDelete()
    {
        var category = Category.Reconstitute(1, "Electronics", null, DateTime.UtcNow);
        _categoryWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(category);
        _productReadRepository.ExistsForCategoryAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        var action = async () => await _handler.Handle(new DeleteCategoryCommand(1), CancellationToken.None);
        await action.Should().ThrowAsync<DomainException>();
        await _categoryWriteRepository.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }
}
