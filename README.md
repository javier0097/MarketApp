# MarketApp

Inventory and finance management for Toma&Ve, a small family-owned grocery
store. It runs locally on a single Windows laptop: one executable serves both
the API and the web UI, which opens in the browser.

- **Backend:** ASP.NET Core (.NET 10), EF Core, SQLite
- **Frontend:** React, TypeScript, Vite, Mantine

## Requirements for development

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22](https://nodejs.org/) or later
- `dotnet ef`, only to create migrations:
  ```bash
  dotnet tool install --global dotnet-ef --version 10.0.12
  ```

## First run after cloning

```bash
npm ci --prefix frontend
dotnet build backend/MarketApp.slnx
```

The first backend build also activates the git hooks (`.githooks/`).

## Development

Run the backend and the frontend in parallel:

| | Command | Editor | URL |
| --- | --- | --- | --- |
| Backend | `dotnet run --project backend/MarketApp.Api` | F5 in Visual Studio | http://localhost:5120 |
| Frontend | `npm run dev --prefix frontend` | F5 in VS Code (open `frontend/`) | http://localhost:5173 |

Use the app at http://localhost:5173: Vite reloads changes instantly and
forwards `/api` requests to the backend.

The development database is `backend/MarketApp.Api/marketapp.db`. It is
created and migrated automatically when the backend starts.

### Migrations

After changing an entity, create a migration:

```bash
dotnet ef migrations add <Name> --project backend/MarketApp.Api --output-dir Data/Migrations
```

It is applied automatically the next time the backend starts, in development
and on the store laptop.

### Tests

| | Command | Where the tests live |
| --- | --- | --- |
| Backend | `dotnet test --solution backend/MarketApp.slnx` | `backend/MarketApp.Api.Tests` |
| Frontend | `npm test --prefix frontend` | next to the code they test, as `*.test.ts` |

`dotnet test` takes `--solution` or `--project` before the path, because the
repo uses the new test platform (see [Development](docs/development.md#tests)).
To rerun the frontend tests on every change while coding, run `npx vitest`
inside `frontend/`.

The backend tests use their own in-memory databases and never touch
`marketapp.db`. Their logs go to
`backend/MarketApp.Api.Tests/bin/Debug/net10.0/logs`.

### Testing agents

Tests and QA are done by two Claude Code agents that cannot see the code (why:
[Development](docs/development.md#testing-agents)). They need the Claude Code
CLI installed, signed in and on the `PATH` (`claude --version` must work).

| Script | What it does |
| --- | --- |
| `.\scripts\test-writer.cmd` | Opens the test-writer. Give it what to test (signatures or an API contract), the rule it must follow and where to write the tests. Run the tests it writes yourself. |
| `.\scripts\qa-tester.cmd` | Opens the qa-tester against the QA app, starting the app if it is not running. Give it the screen, what it is for, its URL and the report name (e.g. `MKA-4-product-form.md`). The report lands in [`docs/qa/`](docs/qa/README.md); the name of an existing report makes it add to that one. |
| `.\scripts\qa-app.cmd` | Runs only the QA app at http://localhost:5130, to run the report's manual test cases or reproduce a finding. |

Leave an agent with `/exit`. The qa-tester's browser opens in its own Edge
window.

To continue an earlier session, run the same script with `--resume` (e.g.
`.\scripts\test-writer.cmd --resume`) and pick it from the list. Always resume
through the script: it is what keeps the agent without `CLAUDE.md` or memory.

The QA app is the app as it is published (frontend built and served by the
backend, one port), with its own database in `C:\ProgramData\MarketApp-QA\`.
That database keeps its data between sessions on purpose.

### Git hooks

- **pre-commit** formats the backend and the frontend and re-stages the
  files that were already staged. It never blocks a commit for formatting.
- **pre-push** runs the backend lint rules and tests, the TypeScript type
  check, ESLint and the frontend tests, and blocks the push if any of them
  fails.

## Publish

From Visual Studio: **Publish** with the `FolderProfile` profile. From a
terminal:

```bash
dotnet publish backend/MarketApp.Api -c Release -o publish
```

Both produce the `publish/` folder: a self-contained Windows executable
(no .NET installation needed) with the frontend build included.

## Install on the store laptop (first time)

1. Zip the contents of `publish/` and copy it with a USB drive. Files
   downloaded from the internet trigger the Windows SmartScreen warning.
2. Extract everything into `C:\Program Files\MarketApp` (requires
   administrator permission).
3. Right-click `MarketApp.Api.exe` → *Send to* → *Desktop (create
   shortcut)*, and rename the shortcut to "Toma&Ve".
4. Double-click the shortcut. The app starts in the background and opens
   the browser. The database is created at
   `C:\ProgramData\MarketApp\marketapp.db`.

## Update the store laptop

1. Publish the new version.
2. On the laptop, stop the app: Task Manager (`Ctrl+Shift+Esc`) →
   *MarketApp.Api* → *End task*, or restart the laptop.
3. Replace the contents of `C:\Program Files\MarketApp` with the new
   `publish/` folder.
4. Open the app. If the version brings database changes, a backup is saved
   first in `C:\ProgramData\MarketApp\backups\`.
