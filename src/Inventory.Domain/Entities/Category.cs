using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public sealed class Category
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    private Category()
    {
    }
    public static Category Create(string name, string? description)
    {
        ValidateName(name);
        var category = new Category
        {
            Name = name,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };

        return category;
    }
    public static Category Reconstitute(int id, string name, string? description, DateTime createdAt)
    {
        return new Category
        {
            Id = id,
            Name = name,
            Description = description,
            CreatedAt = createdAt
        };
    }
    public void UpdateDetails(string name, string? description)
    {
        ValidateName(name);
        Name = name;
        Description = description;
    }
    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Category name is required.");
    }
}
