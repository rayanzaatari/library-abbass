using System.ComponentModel.DataAnnotations;
using System.Reflection;
using LibrarySystem.Web.Models.Account;
using LibrarySystem.Web.Models.Authors;
using LibrarySystem.Web.Models.Books;
using LibrarySystem.Web.Models.Categories;
using LibrarySystem.Web.Models.Users;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Tests.Validation;

// A form that accepts more text than its column can hold ends in an error page.
public class TextLengthTests
{
    [Theory]
    [InlineData(typeof(RegisterViewModel), "Email", typeof(ApplicationUser), "Email")]
    [InlineData(typeof(LibrarianCreateViewModel), "Email", typeof(ApplicationUser), "Email")]
    [InlineData(typeof(AuthorFormViewModel), "Name", typeof(Author), "Name")]
    [InlineData(typeof(CategoryFormViewModel), "Name", typeof(Category), "Name")]
    [InlineData(typeof(BookFormViewModel), "Isbn", typeof(Book), "Isbn")]
    [InlineData(typeof(BookFormViewModel), "Title", typeof(Book), "Title")]
    public void A_form_never_accepts_more_text_than_the_column_holds(
        Type form, string field, Type entity, string column)
    {
        using var database = new TestDatabase();
        using var context = database.CreateContext();
        var columnLength = context.Model.FindEntityType(entity)!.FindProperty(column)!.GetMaxLength();
        var formLength = form.GetProperty(field)!.GetCustomAttribute<StringLengthAttribute>()?.MaximumLength;

        Assert.NotNull(columnLength);
        Assert.NotNull(formLength);
        Assert.True(formLength <= columnLength, $"{form.Name}.{field} allows {formLength}, the column holds {columnLength}.");
    }
}
