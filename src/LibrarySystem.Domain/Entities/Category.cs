using LibrarySystem.Domain.Common;

namespace LibrarySystem.Domain.Entities;

public class Category
{
    private Category() { }

    public Category(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Category_NameRequired");
        Name = name.Trim();

    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Category_NameRequired");
        Name = name.Trim();
    }
}