# Blood Bank Management System

An ASP.NET Core MVC web application that maintains **donor**, **recipient** and **blood stock** records
for a blood bank. It is built **without Entity Framework**: data access uses hand-written SQL and stored
procedures through Dapper on top of `Microsoft.Data.SqlClient`.

## Features

**Donors**
- Register, edit, deactivate and search donors (name or phone, blood group, eligible-only filter)
- Eligibility tracking: age 18-65, weight >= 50 kg, 90 days between donations, temporary deferrals with a reason
- Donation history per donor, with the unit number, expiry and current status of every unit collected

**Recipients and blood requests**
- Register, edit and search recipients (name, phone, hospital, blood group)
- Raise blood requests for a component and quantity with urgency (Routine / Urgent / Emergency) and a required-by date
- The request's blood group is taken from the recipient record, so the two cannot disagree
- Partial issuing is supported; requests move Pending -> PartiallyIssued -> Fulfilled, or Cancelled

**Blood stock**
- Unit-level inventory by blood group and component (whole blood, packed RBC, platelets, plasma)
- Donations received create stock atomically; each component has its own shelf life
- Expiry tracking: an "expiring soon" window, a unit register, and a background job that marks overdue units Expired
- Issuing validates compatibility, expiry and quantity, picks first-expiring units first, and is all-or-nothing

**Dashboard** with counts, a stock matrix, open requests and recent donations.

## Architecture

```
Browser -> Controllers -> Services -> Repositories (Dapper) -> SQL Server (tables + stored procedures)
              |              |
         ViewModels      Business rules + validation (BusinessRuleException)
```

| Layer | Responsibility |
|---|---|
| Controllers | HTTP, model binding, mapping view models to models, user messages |
| Services | Business validation, eligibility evaluation, composing dashboard data |
| Repositories | SQL only; translate SQL business errors into `BusinessRuleException` |
| Stored procedures | Multi-statement stock movements inside one transaction |
| Infrastructure | Connection factory, options, error translator, background expiry sweep |

Dependencies are registered in `Program.cs`. Configuration lives in `appsettings.json`
(`ConnectionStrings:BloodBank`, `BloodBank:ExpirySweepMinutes`, `BloodBank:ExpiringSoonDays`).

## Technology stack

ASP.NET Core MVC (.NET 10, nullable enabled) | Razor views | Bootstrap 5 | jQuery Validation |
Dapper 2.1 | Microsoft.Data.SqlClient 5.2 | SQL Server 2016+

(To use .NET 8 or 9, change `TargetFramework` in `BloodBankManagement.csproj`.)

## Database design

| Table | Purpose |
|---|---|
| `BloodGroups`, `BloodComponents` | Lookups (components carry a shelf life in days) |
| `BloodCompatibility` | Red-cell donor group -> recipient group matrix (27 rows) |
| `Donors` | Profile, last donation date, deferral date and reason, active flag; unique phone |
| `Recipients` | Profile, hospital, blood group |
| `Donations` | One row per collection event (donor, component, date, volume) |
| `BloodUnits` | One row per physical unit: unit number, group, collected and expiry dates, status |
| `BloodRequests` | Recipient demand: component, units requested and issued, urgency, status |
| `StockIssues` | Audit link between a request and each issued unit (a unit can be issued once) |

Relationships: Donor 1-N Donations 1-1 BloodUnits; Recipient 1-N BloodRequests 1-N StockIssues N-1 BloodUnits.
All foreign keys are enforced, status and range rules use CHECK constraints, and indexes cover
donor and recipient names, donor group and last-donation date, the stock lookup
(`Status, ComponentId, BloodGroupId, ExpiryDate`), and the open-request queue.

Stored procedures: `usp_RecordDonation`, `usp_IssueUnits`, `usp_ExpireUnits`.
Business errors are raised with `THROW 50001-50026` and surfaced to the user as messages.

### Business rules

- Eligibility: age 18-65, weight >= 50 kg, no active deferral, 90 days since the last donation.
  This is enforced in `usp_RecordDonation` and mirrored in `EligibilityRules` for display.
- Compatibility: whole blood and packed RBC use the red-cell matrix; plasma and platelets use the reverse direction.
- Issuing prefers an exact group match, then the soonest expiry. It rejects expired or insufficient stock and incompatible source groups.
- A request can only be cancelled while Pending with no units issued.

## Setup and run

1. Start SQL Server (Docker: `docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=YourStrong!Passw0rd -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest`).
2. Run the script: `sqlcmd -S localhost,1433 -U sa -P "YourStrong!Passw0rd" -C -i Database/BloodBank.sql`
3. Adjust `ConnectionStrings:BloodBank` in `appsettings.json` if needed
   (LocalDB: `Server=(localdb)\\MSSQLLocalDB;Database=BloodBankDb;Trusted_Connection=True;TrustServerCertificate=True`).
4. `dotnet restore` then `dotnet run --launch-profile http`, and open http://localhost:5080.

The script is re-runnable and resets all data to the seed set.

## Usage walkthrough

**Dashboard.** Check the summary cards, the stock matrix (amber = fewer than 3 units, red = none) and the open-request queue.

**Donors.** Open *Donors* and use *Register donor* to add one. Search by name or phone, filter by blood group, or tick
*Eligible donors only*. Open a donor to see their eligibility and history. Use *Record donation* to log a
collection, which creates a blood unit in stock and updates the donor's last donation date. Ineligible donors are rejected with a clear message.

**Recipients.** Register recipients with their blood group and hospital. Use *New request* on a recipient row to raise a request.

**Requests.** Pick the recipient, component, units, urgency and required-by date. The list shows open requests
first, with emergencies on top. A request page shows progress and the units issued, and lets you cancel a pending request.

**Stock.** *Inventory* shows the group-by-component matrix. *Unit register* lists individual units (filter by status,
group, component, expiring soon). *Issue stock* takes an open request, a unit count and your name, with an optional source
group. The units issued are listed on the request page.

## Design trade-offs and extensions

- Dapper plus stored procedures: transactional stock logic stays in one place, at the cost of some logic in T-SQL.
- Eligibility rules are duplicated in SQL and C#, so change both together.
- One 90-day rule applies to all components. A production system would track intervals per component.
- Search uses `LIKE '%term%'` and a 200-row cap rather than paging.
- Bootstrap and jQuery load from CDNs, so the UI needs internet access.
- Not included: authentication and roles, audit trail of edits, test-result screening of units, discarding units manually, reports and export.
