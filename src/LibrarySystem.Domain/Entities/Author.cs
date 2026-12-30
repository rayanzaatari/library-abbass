
using LibrarySystem.Domain.Common;

namespace LibrarySystem.Domain.Entities;

public class Author
{

    private Author() { }
    public Author(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Author_NameRequired");
        Name = name.Trim();
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Author_NameRequired");
        Name = name.Trim();
    }

}


