# Unity ResDB Sidecar Third-Party Notices

The sidecar's locked dependency graph is recorded in the committed
`packages.lock.json` files. The win-x64 self-contained runtime includes the
following separately licensed components:

- Microsoft.Data.Sqlite 10.0.10 and Microsoft.Data.Sqlite.Core 10.0.10: MIT.
  See `Microsoft.Data.Sqlite-LICENSE.txt`.
- ModelContextProtocol 1.4.1 and ModelContextProtocol.Core 1.4.1: Apache-2.0,
  with upstream licensing-transition provisions for contributions that remain
  under MIT and for documentation under CC-BY-4.0. See
  `ModelContextProtocol-LICENSE.txt`, copied exactly from upstream commit
  `2b7fd35fbe58dfb9f00eae8b3393e1a7361b5e01`.
- Microsoft.Extensions.Hosting 10.0.10, its Microsoft.Extensions dependency
  graph, and Microsoft.Extensions.AI.Abstractions 10.5.2: MIT. See the MIT
  terms in `dotnet-runtime-LICENSE.txt`.
- SQLitePCLRaw.bundle_e_sqlite3 2.1.12, SQLitePCLRaw.core 2.1.12,
  SQLitePCLRaw.provider.e_sqlite3 2.1.12, and
  SQLitePCLRaw.lib.e_sqlite3 2.1.12: Apache-2.0. See
  `SQLitePCLRaw-LICENSE.txt`.
- SQLite 3.53.3 native amalgamation distributed by SQLitePCLRaw: public
  domain. See `SQLite-PUBLIC-DOMAIN.txt`.
- Microsoft .NET 10.0.8 win-x64 runtime: MIT and the notices listed in
  `dotnet-runtime-LICENSE.txt` and
  `dotnet-runtime-THIRD-PARTY-NOTICES.txt`.

This notice is informational and does not replace the corresponding license
texts.
