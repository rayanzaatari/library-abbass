
namespace LibrarySystem.Domain.Entities;

public class Author
{

	private Author() { }
	public Author(string name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		Name = name.Trim();
	}

	public int Id { get; private set; }
	public string Name { get; private set; } = string.Empty;

	public void Rename(string name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		Name = name.Trim();
	}

}


