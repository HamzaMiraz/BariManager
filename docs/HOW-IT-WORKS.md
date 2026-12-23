# BariManager: How It Works

A running note. It grows with every step, so at the end it explains the whole project from the start.

---

## The full pipeline (big picture)

```
 [ React ]  ──HTTP request──►  [ ASP.NET Core Web API ]  ──EF Core──►  [ PostgreSQL ]
 (browser)  ◄──JSON data────   (C# server, the rules)   ◄──────────   (database)
```

Inside the API, a request travels like this:

```
Request: GET /api/flats
   │
   ▼
Program.cs            starts the app, registers services (AppDbContext), maps controllers
   │
   ▼
Controller            receives the request, decides what to do          (Step 4)
   │
   ▼
AppDbContext          the bridge: C# objects ⇄ database rows
   │   reads the connection string from appsettings.json + user secrets
   ▼
PostgreSQL            the tables, created from our Model classes by a migration
   │
   ▼
Data comes back ──► Controller ──► turned into JSON ──► sent to React
```

How the pieces are connected:

| Piece | File | Connected to |
|---|---|---|
| Models | `Models/*.cs` | Become tables (through DbSets) |
| DbContext | `Data/AppDbContext.cs` | Lists the models (DbSets), holds the table rules |
| Connection string | `appsettings.json` + user secrets | Tells the DbContext where the database is |
| Registration | `Program.cs` → `AddDbContext` | Connects the DbContext + connection string to the app |
| Migration | `Migrations/` (Step 3, Part 6) | Turns the models into real tables |

---

## Step 1: Environment setup

**Why:** The computer needs the tools that build, run and store the app.

| Tool | Job |
|---|---|
| .NET SDK 10 | Builds and runs C# / ASP.NET (`dotnet` command) |
| Node.js + npm | Runs the React development tools, installs JS packages |
| Git | Saves snapshots (versions) of the code |
| PostgreSQL 17 | The database server (runs as a Windows service) |
| psql | Command-line tool to look inside the database |

**Environment variables:** named values that Windows shares with every program. `Path` is a list of folders where Windows looks for commands. We added `C:\Program Files\PostgreSQL\17\bin` so `psql` works everywhere.

Useful psql commands:
```
psql -U postgres -h localhost    log in as postgres on this PC
\l                               list databases
\dt                              list tables (inside a database)
\c barimanager                   switch to the barimanager database
\q                               quit
```

---

## Step 2: Project structure

```
BariManager/
├── .git/                  Git repository (only for this project)
├── .gitignore             files Git must NOT save (bin, obj, .vs, *.user)
├── dotnet-tools.json      local tools (dotnet-ef 10)
├── docs/HOW-IT-WORKS.md   this note
└── backend/BariManager.Api/
    ├── BariManager.Api.slnx       solution: list of projects
    ├── BariManager.Api.csproj     project: .NET version + NuGet packages
    ├── Program.cs                 the app starts here
    ├── appsettings.json           settings (connection string)
    ├── Properties/launchSettings.json   port (5140) + Development mode
    ├── Controllers/               handle requests
    ├── Models/                    data shapes → tables
    └── Data/                      AppDbContext
```

**Why Web API (not MVC):** React builds the pages in the browser. The server only sends data (JSON). MVC is for when the server builds the HTML pages itself.

**Program.cs in 2 halves:**
- Before `builder.Build()`: register services (the things the app needs, like AppDbContext)
- After `Build()`: set up how requests flow (`MapControllers`), then `app.Run()`

**Controller basics:**
- `[Route("[controller]")]`: URL = class name without "Controller"
- `[HttpGet]`: the method runs on a GET request
- The returned C# object is turned into JSON automatically

Commands:
```powershell
git init -b main                              # create the repo (branch: main)
dotnet new tool-manifest                      # local tool list
dotnet tool install dotnet-ef --version 10.*  # EF tool, same major version as .NET
dotnet run                                    # build + start the API (Ctrl+C to stop)
dotnet run --launch-profile https             # start with https
dotnet new gitignore                          # ready-made .gitignore for .NET
git add . ; git commit -m "message"           # save a snapshot
```

**Version rule:** .NET 10 → EF Core 10 (tool and packages must match).

---

## Step 3: Database with EF Core Code First

**Code First:** write C# classes first → EF creates the tables.
**Order:** Model → DbContext → Connection string → Register in Program.cs → Migration → Database

### Part 1: Table design

```
Resident >── Flat ──< FlatDue >── Collection
                         │
                         └──< Payment

Staff ──< Expense >── UtilityBill (1 to 1)
OpeningBalance (one row)
```

| Table | Holds |
|---|---|
| Flat | Each flat, its monthly service charge |
| Resident | Owner / Tenant / Manager of a flat |
| Collection | Something every flat must pay (monthly charge or special, e.g. lift repair) |
| FlatDue | How much ONE flat owes for ONE collection |
| Payment | Money a flat paid against a due (partial payments allowed) |
| Staff | Darwan, cleaner, with salary |
| UtilityBill | A bill that arrived (paid when an Expense points to it) |
| Expense | Money that went out (salary, utility, repair...) |
| OpeningBalance | Money the fund had on day one |

**Calculated, never stored** (so they can never be wrong):
- Paid or not = due amount − sum of payments
- Fund balance = opening balance + all payments − all expenses

### Part 2: Model classes (`Models/`)

The 5 rules EF follows:
1. `Id` → primary key (auto-numbered)
2. `FlatId` + `Flat` → a foreign key column + a navigation property (a link)
3. `List<FlatDue>` → "one has many"
4. `?` (`int?`, `string?`) → optional, the column allows NULL
5. `decimal` → numeric, `DateOnly` → date, `enum` → a fixed list of choices

### Part 3: Packages

```powershell
cd backend\BariManager.Api
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.4
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.16
```
- Npgsql.EntityFrameworkCore.PostgreSQL = EF Core + PostgreSQL driver
- Microsoft.EntityFrameworkCore.Design = needed by `dotnet ef` to create migrations
- Packages are listed in the `.csproj`; the files live in the NuGet cache, not in our folder

### Part 4: DbContext (`Data/AppDbContext.cs`)

```
Controller ──► AppDbContext ──► PostgreSQL
                  │
        DbSet<Flat> Flats  = the "Flats" table
```
- **Constructor** receives `options` (which database, where): passed from Program.cs
- **DbSet** = one table
- **ConfigureConventions** = rules for all properties of a type (money = 2 decimals, enums saved as text)
- **OnModelCreating** = rules for specific tables (unique FlatNumber, one due per flat per collection, Restrict delete so money history is never deleted by accident)

### Part 5: Connection string + registration

**appsettings.json** (no password here, because this file goes to Git):
```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=barimanager;Username=postgres"
}
```

**User secrets** (the full string with the password, stored on this PC only, never in Git):
```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=barimanager;Username=postgres;Password=YOUR_PASSWORD"
dotnet user-secrets list
```
In Development, ASP.NET reads settings in this order, and later ones win:
`appsettings.json` → `appsettings.Development.json` → user secrets → environment variables

**Program.cs**:
```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
```
= "When anyone needs an AppDbContext, create one that uses PostgreSQL with this connection string."

**PowerShell tip:** use single quotes `'...'` for values with special characters (passwords). Inside double quotes, `$` and `` ` `` are changed by PowerShell.

**Prompt tip:** `PS D:\...>` = PowerShell (dotnet, git, cd). `postgres=#` = inside psql (SQL, `\l`, `\q`). Check the prompt before typing.

### Part 6: Migration

```
Models + AppDbContext ──(migrations add)──► Migrations/ (C# plan) ──(database update)──► tables in PostgreSQL
```
```powershell
cd backend\BariManager.Api
dotnet ef migrations add InitialCreate   # write the plan (nothing touches the DB yet)
dotnet ef database update                # run the plan on the DB
```
- `Migrations/xxx_InitialCreate.cs`: `Up()` = apply, `Down()` = undo
- `AppDbContextModelSnapshot.cs`: the current model; EF compares against it to find changes next time
- `__EFMigrationsHistory` table: the list of migrations already applied to this DB
- Migrations = the history of the database, like Git commits for the code

How our C# became SQL:

| C# | SQL created |
|---|---|
| `public int Id` | `"Id" integer GENERATED BY DEFAULT AS IDENTITY` + `PRIMARY KEY` |
| `decimal` + `HavePrecision(12,2)` | `numeric(12,2)` |
| enum + `HaveConversion<string>()` | `text` |
| `int? StaffId` | `"StaffId" integer` (NULL allowed) |
| `int FlatId` | `"FlatId" integer NOT NULL` + `FOREIGN KEY ... REFERENCES "Flats"` |
| `DeleteBehavior.Restrict` | `ON DELETE RESTRICT` |
| `HasIndex(...).IsUnique()` | `CREATE UNIQUE INDEX` |

Changing the model later:
```powershell
dotnet ef migrations add SomeChangeName
dotnet ef database update
dotnet ef migrations remove   # undo the last migration if it was NOT applied yet
```
