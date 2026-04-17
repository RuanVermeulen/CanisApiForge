# Canis Back End Generator

Canis reads a SQL Server database schema and generates a complete layered .NET 8 API solution with full CRUD and optional search support.

The generator is available as both a **CLI** tool and a **Desktop** (Avalonia) application.

## Prerequisites

- .NET 8 SDK
- A running SQL Server instance with the target database

## Build

```bash
dotnet build
```

---

## Desktop Application

The desktop app (`Canis.Desktop`) provides a guided, three-screen workflow for generating and updating projects.

### Running

```bash
dotnet run --project Canis.Desktop
```

### Workflow

#### 1. Setup Screen

Enter connection details and project settings:

| Field | Description |
|---|---|
| **Connection String** | SQL Server connection string |
| **Project Name** | Name for the generated solution (e.g. `Sales`) |
| **Output / Solution Folder** | Directory where the solution will be created or an existing solution lives |
| **Reference Strategy** | `ProjectReferences` (default) or `LocalNuGetPackages` |

Then choose one of:

- **Create New Project** — start a fresh generation. All fields are required.
- **Open Existing Project** — regenerate from an existing `structure.json`. The project name and reference strategy are loaded automatically from the structure file; only Connection String and the solution folder are required.

#### 2. Entity Selection Screen

After connecting, every table in the database is listed. For each table you can toggle:

- **Searchable** — generate a search endpoint with paginated results for this entity.
- **Exclude** — skip this entity entirely during generation.

Press **Generate** to proceed, or **Back** to return to setup.

#### 3. Summary Screen

Displays the results of the generation: project name, tables processed, files created/overwritten/deleted/skipped, and which entities were marked searchable or excluded.

Press **Back to Setup** to start another generation.

> A busy overlay with a progress indicator is shown while the database schema is being read or files are being generated.

---

## CLI

The CLI (`Canis.Cli`) supports the same generation features via command-line arguments.

### Commands

### create

Generate a new project from a database schema.

```
dotnet run --project Canis.Cli -- create \
  --connection "<connection-string>" \
  --name "<project-name>" \
  --output "<output-folder>" \
  [--searchable "Entity1,Entity2"] \
  [--exclude "Entity3,Entity4"] \
  [--reference-strategy ProjectReferences|LocalNuGetPackages]
```

| Argument | Required | Description |
|---|---|---|
| `--connection` | Yes | SQL Server connection string |
| `--name` | Yes | Name for the generated solution (e.g. `Sales`) |
| `--output` | Yes | Directory where the solution will be created |
| `--searchable` | No | Comma-separated list of entity names that should have search endpoints |
| `--exclude` | No | Comma-separated list of entity names to skip during generation |
| `--reference-strategy` | No | `ProjectReferences` (default) or `LocalNuGetPackages` |

**Example:**

```bash
dotnet run --project Canis.Cli -- create \
  --connection "Server=localhost;Database=SalesDb;Trusted_Connection=True;TrustServerCertificate=True" \
  --name "Sales" \
  --output "./generated/Sales" \
  --searchable "Customer,Order,Invoice"
```

If `--searchable` is omitted, all entities still receive full CRUD generation. A `structure.json` file is written to the output folder with an empty `searchableEntities` array.

### update

Regenerate an existing project after schema changes.

```
dotnet run --project Canis.Cli -- update \
  --connection "<connection-string>" \
  --solution "<solution-folder>" \
  [--searchable "Entity1,Entity2"] \
  [--exclude "Entity3,Entity4"]
```

| Argument | Required | Description |
|---|---|---|
| `--connection` | Yes | SQL Server connection string |
| `--solution` | Yes | Path to the previously generated solution folder (containing `structure.json`) |
| `--searchable` | No | Override the searchable entities (if omitted, the existing selection from `structure.json` is preserved) |
| `--exclude` | No | Override the excluded entities (if omitted, the existing selection from `structure.json` is preserved) |

**Example:**

```bash
dotnet run --project Canis.Cli -- update \
  --connection "Server=localhost;Database=SalesDb;Trusted_Connection=True;TrustServerCertificate=True" \
  --solution "./generated/Sales"
```

The update command loads `structure.json` to preserve the project name, reference strategy, and entity selections from the original generation.

---

## Generated Output

The generated solution contains six projects:

| Project | Purpose |
|---|---|
| `ProjectName.Data` | EF Core entities and DbContext |
| `ProjectName.Domain` | DTOs and repository/service interfaces |
| `ProjectName.Contracts` | API request/response models |
| `ProjectName.Repository` | Repository implementations with Mapperly mappers |
| `ProjectName.Services` | Service implementations |
| `ProjectName.Api` | ASP.NET Core controllers and contract mappers |

## File Ownership

- `*.generated.cs` files are overwritten on every generation.
- Base files (without `.generated`) are created only if they don't already exist, so manual customisations are preserved across regenerations.

## Exit Codes

| Code | Meaning |
|---|---|
| `0` | Success |
| `1` | Error (missing arguments, connection failure, generation failure) |
