---
name: optiplant-helpers
description: "Use when: writing database queries, bulk inserts, data reading, temp tables, DTO mapping, transactions, or any ADO.NET data access code in this Optiplant .NET C# backend project. Covers DbExecutor (fluent query API), BulkOperationHelpers (bulk inserts / temp tables), and DataHelpers (manual DbDataReader extraction)."
---

# Optiplant Core — Database Helpers Guide

This skill teaches how to suggest correct code using the three main database helpers in this CDN: **DbExecutor**, **BulkOperationHelpers**, and **DataHelpers**.
`ServerHelpers` is excluded — do NOT suggest it for any of the patterns below.

---

## Namespace

All helpers live in `Optiplant.Core.Services.DataAccess` (under `Services/DataAccess/`). Always add the using when generating code:

```csharp
using Optiplant.Core.Services.DataAccess;
```

For exceptions (DataTypeException, DtoMappingException, TransactionErrorException):

```csharp
using Optiplant.Core.Services.DataAccess.Exceptions;
```

---

## 1. DbExecutor — Fluent Database API

### Core pattern

```
DbExecutor.Execute(connection, query, parameters)
    .[NonQuery() | Scalar<T>() | Reader()]
    .[ToDto<T>() | ToListDto<T>() | MapManual(...)]
```

### Rules

- `connection` **must already be in `Open` state** before calling `Execute()`.
- Parameters are a `Dictionary<string, object>?` — keys include `@` prefix, e.g. `{ "@status", "Active" }`.
- `timeout` and `transaction` are optional named parameters.

### 1.1 NonQuery — INSERT / UPDATE / DELETE

Returns `int` (rows affected).

```csharp
int rows = DbExecutor.Execute(
    connection,
    "UPDATE Products SET Price = @price WHERE Id = @id",
    new Dictionary<string, object> { { "@price", 29.99m }, { "@id", 5 } }
).NonQuery();
```

### 1.2 Scalar — Single value

Returns `T?`. Handles `DBNull` → `default(T)` automatically. Supports nullable types.

```csharp
int count = DbExecutor.Execute(
    connection,
    "SELECT COUNT(*) FROM Users WHERE Status = @status",
    new Dictionary<string, object> { { "@status", "Active" } }
).Scalar<int>();

// Get inserted ID
int newId = DbExecutor.Execute(
    connection,
    "INSERT INTO Orders (CustomerId) OUTPUT INSERTED.Id VALUES (@cid)",
    new Dictionary<string, object> { { "@cid", 42 } }
).Scalar<int>();

// Nullable scalar
DateTime? lastLogin = DbExecutor.Execute(
    connection,
    "SELECT MAX(LastLoginDate) FROM Users WHERE DeptId = @d",
    new Dictionary<string, object> { { "@d", 10 } }
).Scalar<DateTime?>();
```

### 1.3 Reader → Auto DTO mapping (preferred)

`ToDto<T>()` — first row, returns `T?`.  
`ToListDto<T>()` — all rows, returns `List<T>`.

```csharp
// Single row
User? user = DbExecutor.Execute(
    connection,
    "SELECT Id, Name, Email FROM Users WHERE Id = @id",
    new Dictionary<string, object> { { "@id", 123 } }
).Reader().ToDto<User>();

// List
List<Product> products = DbExecutor.Execute(
    connection,
    "SELECT Id, Name, Price FROM Products WHERE CategoryId = @cat",
    new Dictionary<string, object> { { "@cat", 3 } }
).Reader().ToListDto<Product>();
```

**DTO rules for auto-mapping:**
- Properties must be `public` with a setter (`{ get; set; }`).
- Column name matching is **case-insensitive** by default.
- Use `[ColumnName("sql_col_name")]` when C# property name ≠ SQL column name.

```csharp
public class CountryDto
{
    [ColumnName("cod_Pais")]
    public string CountryCode { get; set; } = default!;
    public string Name { get; set; } = default!;
}
```

### 1.4 Reader → Multiple result sets

```csharp
// Two result sets (e.g. from a stored procedure)
var (orderInfo, orderItems) = DbExecutor.Execute(connection, "EXEC GetOrderDetails @id",
    new Dictionary<string, object> { { "@id", 1001 } })
    .Reader()
    .ToListDto<OrderInfo, OrderItem>();

// Three result sets
var (users, roles, perms) = DbExecutor.Execute(connection, "EXEC GetUserData @uid",
    new Dictionary<string, object> { { "@uid", 7 } })
    .Reader()
    .ToListDto<UserDto, RoleDto, PermissionDto>();
```

### 1.5 Reader → Manual mapping

Use `MapManual` for primitives, computed fields, or special null logic.

```csharp
// List of primitives
List<int> ids = DbExecutor.Execute(connection, "SELECT Id FROM ActiveUsers")
    .Reader()
    .MapManual(r => r.GetInt32(0));

// Complex custom mapping
List<Employee> list = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(r => new Employee
    {
        Id       = r.GetValueIdx<int>(0),
        FullName = $"{r.GetValueIdx<string>(1)} {r.GetValueIdx<string>(2)}",
        Salary   = r.GetNullableValueIdx<decimal>(3) ?? 0m
    });

// Single manual row
int? maxSalary = DbExecutor.Execute(connection, "SELECT MAX(Salary) FROM Employees")
    .Reader()
    .MapSingleManual(r => r.IsDBNull(0) ? null : (int?)r.GetInt32(0));
```

### 1.6 Transactions

**With return value:**

```csharp
int newOrderId = DbExecutor.HandleTransaction(connection, transaction =>
{
    int userId = DbExecutor.Execute(
        connection,
        "INSERT INTO Users (Name) OUTPUT INSERTED.Id VALUES (@name)",
        new Dictionary<string, object> { { "@name", "John" } },
        transaction: transaction
    ).Scalar<int>();

    DbExecutor.Execute(
        connection,
        "INSERT INTO UserRoles (UserId, RoleId) VALUES (@uid, @rid)",
        new Dictionary<string, object> { { "@uid", userId }, { "@rid", 1 } },
        transaction: transaction
    ).NonQuery();

    return userId; // auto-commits on return
});
```

**Void transaction:**

```csharp
DbExecutor.HandleTransaction(connection, transaction =>
{
    DbExecutor.Execute(connection, "DELETE FROM TempData", transaction: transaction).NonQuery();
    DbExecutor.Execute(connection, "INSERT INTO TempData SELECT * FROM NewData", transaction: transaction).NonQuery();
    // auto-commits; auto-rollbacks on exception
});
```

Both overloads throw `TransactionErrorException` on failure and rollback automatically.

### 1.7 DataTable / DataSet (legacy only)

```csharp
DataTable table = DbExecutor.Execute(connection, query).Reader().ToDataTable();
DataSet ds      = DbExecutor.Execute(connection, query).Reader().ToDataSet("Users", "Products");
```

---

## 2. BulkOperationHelpers — Bulk Inserts & Temp Tables

**SQL Server only** — uses `SqlBulkCopy` internally. Connection must be a `SqlConnection`.

### When to use

| Scenario | Tool |
|---|---|
| 1 000+ rows insert | `BulkOperationHelpers` |
| Temp table **joined** on a text column | `CreateTempTable` (explicit types + `COLLATE`) |
| Temp table joined only on non-text columns | `CreateTempTableAuto` |
| Throwaway staging, not joined | `CreateTempTableAuto` |
| Legacy ETL / staging | `BulkInsert` |
| < 100 rows | `DbExecutor.NonQuery()` loop |

> **Inferred text columns are `NVARCHAR(MAX)` in tempdb's collation.** That means they
> **cannot be indexed** and a join against a column with a different collation (e.g.
> `Modern_Spanish_CI_AS`) fails at runtime with a collation conflict. When a text column
> takes part in a JOIN, give it an explicit type — either `columnTypeOverrides` on
> `CreateTempTableAuto` or the manual `CreateTempTable`.

### 2.1 CreateTempTableAuto — for staging and non-text joins

Automatically infers SQL types from the C# DTO. Requires a non-empty list.
Throws `NotSupportedException` for a property whose type has no mapping
(`TimeSpan`, `byte[]`, enums, custom types) — pass `columnTypeOverrides` or
`excludeProperties` for those instead of letting them become text.

```csharp
public class PQIChange
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = default!;
    public decimal Price { get; set; }
    public DateTime? LastModified { get; set; }
}

var changes = GetChanges(); // List<PQIChange> with many rows

BulkOperationHelpers.CreateTempTableAuto(
    connection,
    "#TempPQIChanges",
    changes,
    transaction: transaction   // optional
);

// Then use the temp table
DbExecutor.Execute(connection,
    @"UPDATE Products SET Price = t.Price
      FROM Products p INNER JOIN #TempPQIChanges t ON p.ProductId = t.ProductId",
    transaction: transaction
).NonQuery();
```

**With custom column names** (C# property → SQL column):

```csharp
var mapping = new Dictionary<string, string>
{
    { "ProductId",   "prod_id" },
    { "ProductName", "prod_name" },
    { "Price",       "prod_price" }
};

BulkOperationHelpers.CreateTempTableAuto(connection, "#Temp", changes, mapping, transaction);
```

**C# → SQL type map (automatic):**

| C# Type | SQL Type |
|---|---|
| `int` | `INT NOT NULL` |
| `int?` | `INT NULL` |
| `long` | `BIGINT NOT NULL` |
| `bool` | `BIT NOT NULL` |
| `decimal` | `DECIMAL(18,2) NOT NULL` |
| `double` | `FLOAT NOT NULL` |
| `DateTime` | `DATETIME2 NOT NULL` |
| `string` | `NVARCHAR(MAX) NULL` |
| `Guid` | `UNIQUEIDENTIFIER NOT NULL` |
| anything else | **throws `NotSupportedException`** |

Types outside this table (`TimeSpan`, `byte[]`, enums, custom types) are **not** silently
coerced to text — supply `columnTypeOverrides`, or drop them via `excludeProperties`:

```csharp
BulkOperationHelpers.CreateTempTableAuto(
    connection, "#TempPQIChanges", changes,
    columnTypeOverrides: new()
    {
        // Joined against a Modern_Spanish_CI_AS column — must match, and must be indexable.
        ["Sku"]   = "NVARCHAR(50) COLLATE Modern_Spanish_CI_AS NOT NULL",
        ["Price"] = "DECIMAL(18,4) NOT NULL",   // default DECIMAL(18,2) would truncate
    },
    excludeProperties: new[] { "DisplayName" }, // computed property, not a column
    transaction: transaction);
```

### 2.2 CreateTempTable — Full manual control

Use when you need exact SQL type definitions or creating tables without data.
**This is the right choice whenever the temp table is joined on a text column.**

```csharp
var tableColumns = new Dictionary<string, string>
{
    { "Id",          "INT NOT NULL" },
    { "Name",        "NVARCHAR(100) NOT NULL" },
    { "CreatedDate", "DATETIME2 NULL" },
    { "IsActive",    "BIT NOT NULL" }
};

// Create empty table
BulkOperationHelpers.CreateTempTable<object>(
    connection,
    tableColumns,
    "#TempUsers",
    transaction: transaction
);

// Create and populate
var columns = new Dictionary<string, Type>
{
    { "Id", typeof(int) }, { "Name", typeof(string) },
    { "CreatedDate", typeof(DateTime) }, { "IsActive", typeof(bool) }
};
var propertyOrder = new List<string> { "Id", "Name", "CreatedDate", "IsActive" };

BulkOperationHelpers.CreateTempTable(
    connection, tableColumns, "#TempUsers",
    users, propertyOrder, columns, transaction
);
```

### 2.3 BulkInsert — Into existing real tables (IDENTITY-safe)

`BulkInsert` maps DataTable columns to the destination by **column name** (not ordinal position), so it works correctly with real tables that have IDENTITY columns.

**Rule:** Do NOT include the IDENTITY column in `columns` or `propertyOrder`. SqlBulkCopy will skip it automatically and let SQL Server generate the value.

```csharp
// Real table schema: Id INT IDENTITY, CustomerId INT, OrderDate DATETIME, TotalAmount DECIMAL

var columns = new Dictionary<string, Type>
{
    // Do NOT include "Id" — it is an IDENTITY column; SQL Server generates it
    { "CustomerId",  typeof(int) },
    { "OrderDate",   typeof(DateTime) },
    { "TotalAmount", typeof(decimal) }
};
var propertyOrder = new List<string> { "CustomerId", "OrderDate", "TotalAmount" };

BulkOperationHelpers.BulkInsert(
    connection,
    "Orders",         // real table name (no # prefix)
    orders,           // List<Order>
    columns,
    propertyOrder,
    transaction
);
```

> **Why this works:** Column mappings are added by name before `WriteToServer`, so SqlBulkCopy resolves each DataTable column to its matching destination column by name — even if the destination table has an IDENTITY column at position 0. The IDENTITY column is simply not present in the DataTable, so it is skipped.

Tuning for large loads — both optional, both default to today's behaviour:

```csharp
BulkOperationHelpers.BulkInsert(
    connection, "StagingOrders", orders, columns, propertyOrder, transaction,
    bulkCopyTimeout: 300,                                     // default is 30s
    bulkCopyOptions: SqlBulkCopyOptions.TableLock | SqlBulkCopyOptions.KeepNulls);
```

### 2.4 Bulk insert **and get the generated ids back**

`SqlBulkCopy` never returns identity values. Bulk-load into a temp table, then move the
rows across with `OUTPUT` to capture the keys:

```csharp
DbExecutor.HandleTransaction(connection, tx =>
{
    // 1. Stage the rows. No identity column here — the real table generates it.
    BulkOperationHelpers.CreateTempTableAuto(connection, "#StagedBooks", books, transaction: tx);

    // 2. INSERT..SELECT with OUTPUT, capturing the new ids alongside a correlation key.
    return DbExecutor.Execute(connection,
        @"DECLARE @Inserted TABLE (BookId INT, Isbn NVARCHAR(50));

          INSERT INTO Books (Isbn, Title, AuthorId)
          OUTPUT INSERTED.BookId, INSERTED.Isbn INTO @Inserted
          SELECT s.Isbn, s.Title, s.AuthorId FROM #StagedBooks s;

          SELECT BookId, Isbn FROM @Inserted;",
        transaction: tx
    ).Reader().ToListDto<BookIdDto>();
});
```

`OUTPUT` needs a natural key (here `Isbn`) to correlate the generated id back to the source
row — `INSERTED` exposes only the destination table's columns.

---

## 3. DataHelpers — DbDataReader Extension Methods

Use inside `MapManual` callbacks or when building custom manual mappings. Apply as extension methods on `DbDataReader`.

### 3.1 Non-nullable extraction

```csharp
// By column name
var results = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(reader => new ProductDto
    {
        Id      = reader.GetValue<int>("Id"),
        Name    = reader.GetValue<string>("Name"),
        IsActive = reader.GetValue<bool>("IsActive"),
        Price   = reader.GetValue<decimal>("Price")
    });

// By column index (faster, use when column order is guaranteed)
var results2 = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(reader => new ProductDto
    {
        Id    = reader.GetValueIdx<int>(0),
        Name  = reader.GetValueIdx<string>(1)
    });
```

### 3.2 Nullable extraction

```csharp
// Value types → T?  (by name)
var results = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(reader => new UserDto
    {
        OptionalId = reader.GetNullableValue<int>("OptionalId"),
        LastLogin  = reader.GetNullableValue<DateTime>("LastLoginDate"),
        Discount   = reader.GetNullableValue<decimal>("Discount"),
        // Strings use their own method (reference type)
        Email      = reader.GetNullableString("Email"),
        Phone      = reader.GetNullableString("Phone")
    });

// By column index
var results2 = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(reader => new UserDto
    {
        Discount = reader.GetNullableValueIdx<decimal>(2),
        Phone    = reader.GetNullableStringIdx(3)
    });
```

### 3.3 Advanced helpers

```csharp
// Safe fallback — never throws, returns default if column is missing or null
var results = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(reader => new TaskDto
    {
        Priority = reader.GetValueOrDefault<int>("Priority", 0),
        Status   = reader.GetValueOrDefault<string>("Status", "Pending"),
        IsActive = reader.GetValueOrDefault<bool>("IsActive", true)
    });

// Check whether an optional column exists before reading it
var results2 = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(reader => new TaskDto
    {
        Priority = reader.HasColumn("Priority") ? reader.GetValue<int>("Priority") : 0
    });

// Inspect all column names returned by the query (useful for debugging)
var columnNames = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapSingleManual(reader => reader.GetColumnNames());
```

### 3.4 Typical manual mapping pattern

```csharp
List<OrderDto> orders = DbExecutor.Execute(connection, query, parameters)
    .Reader()
    .MapManual(r => new OrderDto
    {
        Id          = r.GetValue<int>("OrderId"),
        CustomerRef = r.GetNullableString("CustomerRef"),
        Total       = r.GetValue<decimal>("Total"),
        Discount    = r.GetNullableValue<decimal>("Discount"),
        CreatedAt   = r.GetValue<DateTime>("CreatedAt"),
        Notes       = r.GetNullableStringIdx(5)
    });
```

---

## Decision Guide

| Goal | Use |
|---|---|
| SELECT → DTO auto-mapping | `DbExecutor...Reader().ToDto<T>()` / `ToListDto<T>()` |
| INSERT / UPDATE / DELETE | `DbExecutor...NonQuery()` |
| SELECT single value | `DbExecutor...Scalar<T>()` |
| Custom / primitive mapping | `DbExecutor...Reader().MapManual(r => ...)` + `DataHelpers` methods |
| Multiple result sets | `Reader().ToListDto<T1, T2>()` or `MapManual<T1, T2>(m1, m2)` |
| Transactions | `DbExecutor.HandleTransaction(connection, tx => { ... })` |
| Temp table joined on a text column | `BulkOperationHelpers.CreateTempTable(...)` |
| Temp table, staging / non-text joins | `BulkOperationHelpers.CreateTempTableAuto(...)` |
| Bulk into existing table | `BulkOperationHelpers.BulkInsert(...)` (exclude IDENTITY col) |
| Need the generated ids back | `SqlBulkCopy` into a temp table, then `INSERT..SELECT ... OUTPUT INSERTED.id INTO ...` |
| Column name mismatch | `[ColumnName("sql_col")]` on DTO property |
| Safe null read with fallback | `reader.GetValueOrDefault<T>(col, default)` |

---

## Common Mistakes to Avoid

- **Never** pass a closed connection — open it before calling `Execute()`.
- **Never** suggest `ServerHelpers` for any of the patterns in this skill.
- `BulkOperationHelpers` is **SQL Server only** — it uses `SqlBulkCopy`. On a PostgreSql
  connection it throws `NotSupportedException`. Do not reach for it in provider-agnostic code.
- Do NOT rely on `CreateTempTableAuto` for a text column you intend to **JOIN** — the inferred
  `NVARCHAR(MAX)` cannot be indexed and carries tempdb's collation. Use `columnTypeOverrides`
  or `CreateTempTable`.
- Do NOT use `GetNullableValue<T>` for `string` — use `GetNullableString()` instead.
- `CreateTempTableAuto` **requires** a non-empty list; validate before calling.
- `CreateTempTable` **drops** an existing temp table of the same name without warning. Within one
  transaction/connection, reusing a name discards the earlier rows — pass `failIfExists: true`
  to catch the collision.
- `propertyOrder` and `columns` are matched **positionally** and must be the same length; the
  destination mapping itself is **by name**.
- Parameters dictionary keys **must** include `@` prefix to match SQL parameter names.
- When using `ColumnNameAttribute`, the attribute is in `Optiplant.Core.Services.DataAccess` (the same namespace as `DbExecutor`) — no separate using needed.
- When using `BulkInsert` on a real table with an IDENTITY column, **do NOT include** the identity column in `columns` or `propertyOrder` — let SQL Server generate it.
