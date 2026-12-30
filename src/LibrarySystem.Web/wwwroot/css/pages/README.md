# Page CSS

One file per view that needs its own styles, named `controller-action.css`
(for example `account-login.css`). Styles used by several pages go in `../site.css`.

Load the file from the view, never with a `style` attribute or a style block:

```cshtml
@section Styles {
    <link rel="stylesheet" href="~/css/pages/account-login.css" asp-append-version="true" />
}
```
