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

---

## Step 4: API endpoints

```
React ──HTTP──► Controller (the door) ──► AppDbContext ──► PostgreSQL
```

### Part 1: Scalar test page

```
Controllers ──► OpenAPI description (/openapi/v1.json) ──► Scalar page (/scalar)
```
```powershell
dotnet add package Scalar.AspNetCore --version 3.6.0
```
```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar  (test page, development only)
}
```
Open `http://localhost:5140/scalar` → pick an endpoint → Test Request → Send.

### Part 2: Flats API (the pattern every other API repeats)

```
POST /api/flats  {"flatNumber":"3B","floor":3,"monthlyServiceCharge":3000}
   │
   ▼
[ApiController] checks the DTO rules ([Required], [Range]) → 400 if wrong
   │
   ▼
FlatsController.Create(CreateFlatDto input)
   │  DTO → Model (Flat)
   ▼
_db.Flats.Add(flat);  await _db.SaveChangesAsync();   → SQL INSERT
   │
   ▼
Model → DTO (FlatDto) → JSON → 201 Created
```

**Files:** `Dtos/FlatDtos.cs`, `Controllers/FlatsController.cs`

**DTO (Data Transfer Object):** the shape of data going IN or OUT of the API. Separate from the Model because:
- The client cannot set fields it should not (e.g. `Id`)
- Returning Models directly can loop forever (Flat → Dues → Flat → ...)
- The database can change without breaking React

**Dependency injection:** the controller asks for `AppDbContext` in its constructor; ASP.NET creates and gives it (because of `AddDbContext` in Program.cs).

| Endpoint | Does | EF code | Result |
|---|---|---|---|
| `GET api/flats` | list | `.OrderBy().Select().ToListAsync()` | 200 |
| `GET api/flats/{id}` | one | `FindAsync(id)` | 200 / 404 |
| `POST api/flats` | add | `Add()` + `SaveChangesAsync()` | 201 / 409 if number exists / 400 |
| `PUT api/flats/{id}` | edit (and deactivate) | change properties + `SaveChangesAsync()` | 200 / 404 / 409 |

- No DELETE: flats have money history → set `IsActive = false`
- `async` / `await`: while waiting for the database, the server can serve other requests
- EF **change tracking**: change a loaded object's properties, then `SaveChangesAsync()` → EF writes only what changed (UPDATE)

HTTP status codes: 200 OK, 201 Created, 400 Bad Request (invalid input), 404 Not Found, 409 Conflict (duplicate).

### Part 3: Residents API (links between tables)

**Files:** `Dtos/ResidentDtos.cs`, `Controllers/ResidentsController.cs`

| Endpoint | Does |
|---|---|
| `GET api/residents` | all residents (with their flat number) |
| `GET api/residents?flatId=3` | residents of one flat (query string filter) |
| `GET api/residents/{id}` | one resident |
| `POST api/residents` | add (the flat must exist → else 400) |
| `PUT api/residents/{id}` | edit, or moved out (`IsActive = false`) |

Working with links:
- **Save a link:** set only the foreign key: `FlatId = input.FlatId`
- **Read through a link in a query:** `.Select(r => r.Flat!.FlatNumber)` → EF writes the SQL JOIN for us
- **Load a linked object with the row:** `.Include(r => r.Flat)`
- **Optional filter:** `var query = _db.Residents.AsQueryable(); if (...) query = query.Where(...);`
  The query runs only at `ToListAsync()`, so filters can be added step by step

**Enums as text in JSON** (Program.cs):
```csharp
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
```
React sends and receives `"Owner"` instead of `0`.

**Build tip:** "file is locked by BariManager.Api" = the server is still running. Stop it (Ctrl+C) before building.

### Part 4: Collections API (business logic)

**Files:** `Dtos/CollectionDtos.cs`, `Controllers/CollectionsController.cs`

```
POST /api/collections  {"title":"Lift repair","type":"Special","totalAmount":60000,...}
   │
   ▼
Business rules: no duplicate monthly charge (409), Special needs TotalAmount (400)
   │
   ▼
Load active flats ──► for each flat: collection.Dues.Add(new FlatDue { FlatId, Amount })
   │     Monthly: Amount = flat.MonthlyServiceCharge
   │     Special: Amount = TotalAmount ÷ number of flats
   ▼
ONE SaveChangesAsync() = one transaction → Collection + all FlatDues saved together, or nothing
```

| Endpoint | Does |
|---|---|
| `GET api/collections?year=&month=` | list with FlatCount, TotalDue, TotalPaid |
| `GET api/collections/{id}` | every flat's due: Amount, Paid, Remaining, Status (Paid / Partial / Unpaid) |
| `POST api/collections` | create + auto-create dues for every active flat |
| `DELETE api/collections/{id}` | only if no payments yet (fix mistakes) → 204 |

Ideas:
- **Business logic** = the rules of the building, written in the controller (later it can move to a "service" class)
- **Adding children through the parent:** `collection.Dues.Add(...)` → EF saves the parent first, then fills `CollectionId` in each due
- **Transaction:** one `SaveChangesAsync()` = all or nothing
- **Calculated in the database:** `d.Payments.Sum(p => p.Amount)` → SQL `SUM`. The status is never stored, so it is always correct
- **Delete with Restrict:** remove the children (dues) first, then the parent

### Part 5: Payments API (validation rules)

**Files:** `Dtos/PaymentDtos.cs`, `Controllers/PaymentsController.cs`

```
POST /api/payments  {"flatDueId":3,"amount":1500,"paidDate":"2027-01-05","method":"Bkash"}
   │
   ▼
Load the due + sum of payments already made (one SQL query)
   │
   ▼
Rules: due exists? (400)  already fully paid? (400)  amount > remaining? (400)
   │
   ▼
Add Payment → SaveChangesAsync → 201
   │
   ▼
GET /api/collections/{id} now shows that flat as Partial / Paid
```

| Endpoint | Does |
|---|---|
| `GET api/payments?flatId=&collectionId=` | payment history (optional filters) |
| `GET api/payments/{id}` | one payment |
| `POST api/payments` | pay all or part of a due |

- No PUT / DELETE: a payment is money history. Corrections will come with the audit log (v2)
- Two links deep in one query: `p.FlatDue!.Flat!.FlatNumber` → EF joins 3 tables
- Partial payments: several payments for one due; status = sum of payments vs due amount

### Part 6: Money out (Staff, Utility bills, Expenses)

**Files:** `Dtos/MoneyOutDtos.cs`, `Controllers/StaffController.cs`, `Controllers/UtilityBillsController.cs`, `Controllers/ExpensesController.cs`

```
Salary:   POST api/expenses {category:"Salary", staffId:1, ...}   → Expense (StaffId filled)
Repair:   POST api/expenses {category:"Repair", ...}              → Expense
Bill:     POST api/utility-bills {...}       → UtilityBill (unpaid)
          POST api/utility-bills/5/pay       → creates Expense (UtilityBillId = 5) → bill is paid
```

| Endpoint | Does |
|---|---|
| `GET/POST api/staff`, `GET/PUT api/staff/{id}` | darwan, cleaner (PUT to deactivate) |
| `GET api/utility-bills?year=&month=&unpaidOnly=true` | bills + IsPaid |
| `POST api/utility-bills` | a bill arrived (409 if that type/month exists) |
| `POST api/utility-bills/{id}/pay` | pay it → linked Expense created |
| `DELETE api/utility-bills/{id}` | only unpaid bills |
| `GET api/expenses?year=&month=&category=` | where the money went |
| `POST api/expenses` | salary (needs StaffId, one per month) / repair / cleaning / other |

Ideas:
- **Action endpoint:** `POST api/utility-bills/{id}/pay` = a URL for an action ("pay"), not just a table
- **One place for one job:** utility expenses are created only through `/pay`, so a bill and its expense can never disagree
- "Is it paid?" = `b.Expense != null` → calculated from the link, never stored
- Rules per category: Salary needs StaffId and only once per staff per month

### Part 7: Dashboard (transparency reports)

**Files:** `Dtos/DashboardDtos.cs`, `Controllers/OpeningBalanceController.cs`, `Controllers/DashboardController.cs`

| Endpoint | Answers |
|---|---|
| `GET / PUT api/opening-balance` | the fund's starting money (one row, "upsert") |
| `GET api/dashboard/balance` | How much money do we have? = Opening + all payments − all expenses |
| `GET api/dashboard/monthly?year=&month=` | received, spent, spent by category, unpaid dues, unpaid bills, salary status |
| `GET api/dashboard/flat-balances?onlyOwing=true` | how much each flat owes in total |

New ideas:
- **Read-only report controller:** stores nothing; everything is calculated from the other tables, so it is always correct
- **`SumAsync`** → SQL `SUM` (0 when there are no rows)
- **`GroupBy`** → SQL `GROUP BY`: one total per category
- **Date range for a month:** `from = new DateOnly(year, month, 1); to = from.AddMonths(1);` → `date >= from && date < to`
- **`Any()`** → SQL `EXISTS`: "was the salary paid?" without loading the rows
- **Many small queries → one DTO**: React gets the whole month in one request
- **Upsert:** load the row; if null → create it; then set the values and save

**EF translation error** ("The LINQ expression ... could not be translated"): EF could not turn the C# into SQL.
Fix: keep the query SQL-friendly (anonymous types `new { ... }`) for Where/OrderBy, and convert to the DTO at the end.
```csharp
.GroupBy(e => e.Category)
.Select(g => new { Category = g.Key, Total = g.Sum(e => e.Amount) })
.OrderByDescending(c => c.Total)          // sort on the anonymous type: OK
.Select(c => new CategoryTotalDto(c.Category, c.Total))   // DTO last
```
Always test report queries: a build success does not mean EF can translate the query.

---

## Step 5: React frontend (JavaScript + Vite)

### Part 1: Create the project
```powershell
cd D:\ASP.NET\BariManager
npm create vite@latest frontend -- --template react   # linter: ESLint
cd frontend
npm install        # download the packages listed in package.json → node_modules
npm run dev        # start → http://localhost:5173  (Ctrl+C to stop)
```
Run 2 terminals while developing: backend `dotnet run` (5140) + frontend `npm run dev` (5173).

### Part 2: How React runs
```
index.html (<div id="root">) ──► src/main.jsx (draw <App/> in root) ──► src/App.jsx (what you see)
```
Files you edit: `vite.config.js` (once), `src/main.jsx` (once), `src/App.jsx`, `src/api.js`, `src/pages/*.jsx`, `src/index.css`.
Files you never touch: `index.html`, `package-lock.json`, `eslint.config.js`, `node_modules/`.

The 4 React basics:
| Thing | Meaning |
|---|---|
| Component | a function that returns what to show (a button, a card, a whole page) |
| JSX | HTML inside JavaScript; `{ }` puts a value in it |
| `useState` | memory: change it with `setX(...)` → React redraws the screen |
| `useEffect(() => {...}, [])` | run once when the component opens (load data) |

Rule: when state changes, React runs the whole component function again (redraw).
Code written directly in the function runs on every redraw → put API calls inside `useEffect(..., [])`.

| | API calls | Screen |
|---|---|---|
| neither | every redraw | stuck on 0 |
| only useState | forever (loop) | shows data, but loops |
| only useEffect | once | stuck on 0 |
| both | once | shows data ✅ |

### Part 3: Connect to the API
```
App.jsx → useEffect → apiGet('/api/dashboard/balance')
   → Vite (5173) proxy "/api" → ASP.NET (5140) → JSON → setBalance(data) → redraw
```
- `vite.config.js`: `server: { proxy: { '/api': 'http://localhost:5140' } }`
  The browser blocks calls to a different address (CORS). The proxy makes it look like one address. Restart Vite after changing this file.
- `src/api.js`: `apiGet(url)` and `apiSend(method, url, body)` → every page uses these; they throw the backend's error message
- A page has 3 states: `Loading...` (data is null) / `Error: ...` / the data

### Part 4: Menu + pages (react-router)
```
main.jsx <BrowserRouter> → App.jsx: menu (NavLink) + <Routes>
   URL /flats → <Route path="/flats" element={<Flats/>}> → pages/Flats.jsx
```
- `NavLink` changes the URL without reloading the page; the matching link gets class `active`.
- One file per page in `src/pages/`; shared pieces in `src/components/`.

### Part 5: Dashboard
```
Dashboard.jsx → useEffect([year, month]) → Promise.all([balance, monthly, flat-balances]) → set... → cards + tables
```
- `[year, month]` in useEffect = reload whenever the month picker changes.
- `Promise.all` = call 3 APIs at the same time, wait for all of them.

### Part 6: Flats + Residents (forms)
```
Flats.jsx → handleChange (typing) → form state
         → handleSubmit → apiSend POST/PUT /api/flats → loadFlats() → redraw
         → "Residents" → <ResidentsPanel key={flat.id} flat={flat}/>
```
- Controlled input: `value={form.x}` + `onChange` → state is the single source of truth.
- `e.preventDefault()` stops the browser reloading the page on submit.
- Props = data passed from parent to child. `key` change = brand-new child (old state thrown away).

### Part 7: Collections + Payments
```
Collections.jsx → setSelectedId → <CollectionDetail id onChanged={loadCollections}/>
CollectionDetail.jsx → startPay(due) → handlePay → POST /api/payments
   → loadDetail() (this box) + onChanged() (parent list refreshes)
```
- Props can carry functions: the child calls `onChanged()` to tell the parent "reload".
- `{cond && <input/>}` = show a field only sometimes (total amount only for Special).
- `array.reduce(...)` = add up a list (total of payments).

### Part 8: Expenses, Bills, Staff
```
Bills.jsx → payBill → POST /api/utility-bills/{id}/pay → server creates the Utility expense
Expenses.jsx → Salary → handleStaffChange (auto-fills amount + description) → POST /api/expenses
```
- Utility expenses only come from "Pay" on Bills → every bill matches exactly one expense.
- `confirm('...')` = the browser's "are you sure?" box.

### Part 9: Commit
```powershell
git add .
git commit -m "Add React frontend: ..."
```
`.gitignore` keeps `node_modules/` and `dist/` out of git.
