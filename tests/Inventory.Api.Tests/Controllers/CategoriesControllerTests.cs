using FluentAssertions;
using Inventory.Api.Contracts.Categories;
using Inventory.Api.Controllers;
using Inventory.Application.Categories.Commands.CreateCategory;
using Inventory.Application.Categories.Commands.DeleteCategory;
using Inventory.Application.Categories.Commands.UpdateCategory;
using Inventory.Application.Categories.Dtos;
using Inventory.Application.Categories.Queries.GetCategories;
using Inventory.Application.Categories.Queries.GetCategoryById;
using Inventory.Application.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Inventory.Api.Tests.Controllers;

public sealed class CategoriesControllerTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly CategoriesController _sut;
    public CategoriesControllerTests()
    {
        _sut = new CategoriesController(_mediator);
    }
    private static CategoryDto SampleCategory(int id = 1) => new(id, "Electronics", "Devices", DateTime.UtcNow);
    [Fact]
    public async Task GetCategories_ReturnsOkWithPagedResult()
    {
        var paged = new PagedResult<CategoryDto>([SampleCategory()], 1, 1, 20);
        _mediator.Send(Arg.Any<GetCategoriesQuery>()).Returns(paged);
        var result = await _sut.GetCategories();
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(paged);
    }
    [Fact]
    public async Task GetCategoryById_ReturnsOkWithCategory()
    {
        var category = SampleCategory();
        _mediator.Send(Arg.Any<GetCategoryByIdQuery>()).Returns(category);
        var result = await _sut.GetCategoryById(1);
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(category);
    }
    [Fact]
    public async Task CreateCategory_ReturnsCreatedAtActionWithCategory()
    {
        var category = SampleCategory();
        _mediator.Send(Arg.Any<CreateCategoryCommand>()).Returns(category);
        var request = new CreateCategoryRequest("Electronics", "Devices");
        var result = await _sut.CreateCategory(request);
        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.ActionName.Should().Be(nameof(CategoriesController.GetCategoryById));
        created.Value.Should().BeSameAs(category);
    }
    [Fact]
    public async Task UpdateCategory_ReturnsOkWithCategory()
    {
        var category = SampleCategory();
        _mediator.Send(Arg.Any<UpdateCategoryCommand>()).Returns(category);
        var request = new UpdateCategoryRequest("Electronics", "Devices");
        var result = await _sut.UpdateCategory(1, request);
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(category);
    }
    [Fact]
    public async Task DeleteCategory_ReturnsNoContent()
    {
        var result = await _sut.DeleteCategory(1);
        result.Should().BeOfType<NoContentResult>();
        await _mediator.Received(1).Send(Arg.Is<DeleteCategoryCommand>(c => c.Id == 1));
    }
}
