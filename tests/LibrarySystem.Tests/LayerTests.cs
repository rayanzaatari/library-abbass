using System.Reflection;
using LibrarySystem.Application.Books;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Tests;

// The inner layers must not know which database or web framework is used.
public class LayerTests
{
    [Fact]
    public void Domain_depends_on_no_other_project_or_package() =>
        Assert.Empty(References(typeof(Book).Assembly));

    [Fact]
    public void Application_depends_only_on_domain() =>
        Assert.Equal(["LibrarySystem.Domain"], References(typeof(BookService).Assembly));

    private static IEnumerable<string> References(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(name => !name.StartsWith("System."));
}
