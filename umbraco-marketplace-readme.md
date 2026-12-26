Runs the [YAF.NET](https://yetanotherforum.net) (YetAnotherForum.NET) forum inside an Umbraco site at `/Forums`,
with **single sign-on through Umbraco Members**: members log in once on the site and are logged in to the forum.

| | Version |
|---|---|
| Umbraco | 19 (.NET 11) |
| YAF.NET | 4.2.2 |

## Features

- **Single sign-on:** the Umbraco member login is the forum login. Logging out of the forum logs out of the site.
- **Automatic forum accounts:** the forum user is created the first time a member opens the forum.
- **Accounts managed by Umbraco:** the forum's login, register and password pages redirect to your Umbraco member
  pages; YAF's own account features (login box, password change, two-factor, account deletion, ...) are hidden.
- **Isolated from Umbraco:** YAF's middlewares only run for forum requests, never for Umbraco content,
  backoffice or API requests. No changes to `UseUmbraco()` needed.
- **Backoffice dashboard:** a "Forums" dashboard in the Content section links to the forum and its administration.
- Works with SQL Server, SQLite, MySQL and PostgreSQL; the forum tables can live in the Umbraco database.

## Installation

1. Add the packages (plus the YAF data provider you use):

   ```cmd
   dotnet add package YAFNET.Umbraco.Forums
   dotnet add package YAFNET.Data.SqlServer   # or .Sqlite / .MySql / .PostgreSQL
   ```

2. In `Program.cs`, add one line before `builder.Build()`:

   ```csharp
   builder.AddYafForums();   // YAF.NET under /Forums (switches the service provider to Autofac)
   ```

3. Add the YAF connection string, `BoardConfiguration` and the `YafForums` options (login/register URLs)
   to `appsettings.json`.

4. Open `/Forums` and run the YAF install wizard. The superuser you create there becomes a forum admin when an
   Umbraco member with the same username logs in.

The full configuration reference, a sample site and the known limitations are in the
[documentation on GitHub](https://github.com/YAFNET/YAF.Umbraco.Plugins.Forums#readme).

## Trademarks

Umbraco and the Umbraco logo are trademarks of Umbraco A/S. This project is not affiliated with or
endorsed by Umbraco A/S.
