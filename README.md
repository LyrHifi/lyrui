# LyrUi

The shared web interface of LyrHifi: Razor components that a host runs in the browser
(Blazor WebAssembly) or in an app.

- **`LyrHifi.Ui.Models`**: the records the interface exchanges with the server, with their JSON
  (`ModelsJsonContext`).
- **`LyrHifi.Ui`**: the pages, the layout and the components, built on
  [Fluent UI Blazor](https://github.com/microsoft/fluentui-blazor).
  - **Routing**: `Routes` with an access check per page (`[PageAccess]`): login, first setup,
    signed-in pages.
  - **Services** (`Services/`): the API client with the CSRF token, the session (`AuthState`), the
    live state of players and settings (`LiveState`), toasts, the profile editor draft.
  - **Texts** (`Localization/`): English and Italian resources, read through
    `IStringLocalizer<Strings>`.
  - **Theme**: the system's light or dark scheme, on the Fluent UI tokens (`wwwroot/theme.css`).
  - **Inside LyrDroid** (`Embedding`): the app opens the pages with `?embedded=light` or
    `?embedded=dark` and `?language=`; the pages take its theme and language and have no
    choice of the language and no sign out.

A host provides what depends on it: the `HttpClient` of the server, the live channel
(`ILiveChannel`), the language store (`IUiLanguage`) and the file saver (`IFileSaver`).
`AddLyrUi()` registers the rest.

## Build

```sh
dotnet build
```

.NET 10 SDK. Hosts reference `src/LyrHifi.Ui/LyrHifi.Ui.csproj`.

## License

GPL-3.0-or-later.
