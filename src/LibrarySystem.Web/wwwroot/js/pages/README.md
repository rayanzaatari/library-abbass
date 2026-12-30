# Page JavaScript

One file per view that needs its own script, named `controller-action.js`
(for example `account-login.js`). Code used by several pages goes in `../site.js`.

Load the file from the view, never with an inline script:

```cshtml
@section Scripts {
    <script src="~/js/pages/account-login.js" asp-append-version="true"></script>
}
```

Attach events with `addEventListener` on an `id` or `data-` attribute,
not with `onclick` or similar attributes in the HTML.
