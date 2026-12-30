using LibrarySystem.Application.Authors;
using LibrarySystem.Application.Books;
using LibrarySystem.Application.Categories;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Models.Books;
using LibrarySystem.Web.Models.Shared;
using LibrarySystem.Web.Models.Stock;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Web.Controllers;

// Everyone who is signed in can browse (Index and Details).
// The actions that change books ask for a staff role on top of that.
[Authorize]
public class BooksController(
    IBookService bookService,
    IAuthorService authorService,
    ICategoryService categoryService,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, int page = 1)
    {
        var books = await bookService.SearchAsync(search, categoryId, page);

        // Keep the search when the user goes to another page.
        var routeValues = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search)) routeValues["search"] = search;
        if (categoryId is not null) routeValues["categoryId"] = categoryId.Value.ToString();

        return View(new BookListViewModel
        {
            Search = search,
            CategoryId = categoryId,
            Categories = await GetCategoryChoicesAsync(),
            Books = books.Items.Select(BookViewModel.From).ToList(),
            Pager = PagerViewModel.From(books, routeValues),
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var book = await bookService.GetAsync(id);
        if (book is null) return NotFound();

        var isStaff = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Librarian);
        var movements = isStaff ? await bookService.GetMovementsAsync(id) : [];

        return View(new BookDetailsViewModel
        {
            Book = BookViewModel.From(book),
            IsStaff = isStaff,
            Movements = movements.Select(StockMovementViewModel.From).ToList(),
        });
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Staff)]
    public async Task<IActionResult> Create() => await FormAsync(new BookCreateViewModel());

    [HttpPost]
    [Authorize(Roles = AppRoles.Staff)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync(model);
        }

        try
        {
            // The "!" is safe: [Required] already made sure these have a value.
            await bookService.CreateAsync(
                model.Isbn, model.Title, model.AuthorId!.Value, model.CategoryId!.Value, model.OpeningStock!.Value);
        }
        catch (DomainException ex)
        {
            AddError(ex);
            return await FormAsync(model);
        }

        TempData["Success"] = localizer["Book_Created"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Staff)]
    public async Task<IActionResult> Edit(int id)
    {
        var book = await bookService.GetAsync(id);
        if (book is null) return NotFound();

        return await FormAsync(new BookEditViewModel
        {
            Isbn = book.Isbn,
            Title = book.Title,
            AuthorId = book.AuthorId,
            CategoryId = book.CategoryId,
            RowVersion = book.RowVersion,
        });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Staff)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync(model);
        }

        bool found;
        try
        {
            found = await bookService.UpdateAsync(
                id, model.Isbn, model.Title, model.AuthorId!.Value, model.CategoryId!.Value, model.RowVersion);
        }
        catch (DomainException ex)
        {
            AddError(ex);
            return await FormAsync(model);
        }
        if (!found) return NotFound();

        TempData["Success"] = localizer["Book_Updated"].Value;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Shows the create or edit page. The dropdown choices aren't posted back,
    // so they must be loaded every time the form is shown.
    private async Task<IActionResult> FormAsync(BookFormViewModel model)
    {
        var authors = await authorService.GetAllAsync();
        model.Authors = authors.Select(a => new SelectListItem(a.Name, a.Id.ToString())).ToList();
        model.Categories = await GetCategoryChoicesAsync();
        return View(model);
    }

    private async Task<IReadOnlyList<SelectListItem>> GetCategoryChoicesAsync()
    {
        var categories = await categoryService.GetAllAsync();
        return categories.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
    }

    // Puts the message next to the field that caused it.
    private void AddError(DomainException ex)
    {
        var field = ex.Code switch
        {
            "Book_IsbnTaken" or "Book_IsbnRequired" => nameof(BookFormViewModel.Isbn),
            "Book_TitleRequired" => nameof(BookFormViewModel.Title),
            "Book_AuthorNotFound" => nameof(BookFormViewModel.AuthorId),
            "Book_CategoryNotFound" => nameof(BookFormViewModel.CategoryId),
            _ => string.Empty,
        };
        ModelState.AddModelError(field, localizer[ex.Code]);
    }
}
