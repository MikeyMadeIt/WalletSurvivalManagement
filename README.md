## Wallet Survival Management System

A VB.NET console-based financial management application designed to help users monitor their wallet balance, manage income and expenses, set budgets, track savings goals, and estimate how long their remaining money can last.

## Project Overview

The Wallet Survival Management System focuses on personal financial awareness and money management. It provides a simple console interface where users can record transactions, monitor spending habits, manage budgets, and evaluate their financial situation.

## Features

- Wallet Management: Manage wallet information and monitor available balance.
- Income Management: Record and manage sources of income.
- Expense Management: Record, categorize, and monitor expenses.
- Budget Management: Set spending limits and track budget usage.
- Savings Management: Create savings goals and monitor contributions.
- Transaction History: View and search recorded transactions.
- Financial Reports: Generate financial summaries and spending reports.
- Survival Analysis: Estimate how many days the remaining balance can support the user's expenses.

## Technology Stack

Component| Technology
Programming Language| VB.NET
Framework| .NET 10
Application Type| Console Application
Database| SQLite
Database Library| Microsoft.Data.Sqlite
Development Environment| GitHub Codespaces / Visual Studio

## Project Structure

- "WalletSurvivalManagement/" - Main VB.NET application.
- "docs/" - Project documentation, pseudocode, flowcharts, database design, and team guidelines.
- ".gitignore" - Specifies files excluded from Git tracking.

## Data Structures and Algorithms

The project incorporates data structures and algorithms as part of its implementation.

Implemented data structures:

- `TransactionList` buffers in-memory transaction collections supplied to search, sort, and grouping operations.
- `ExpenseDictionary` stores category totals while expenses are grouped.
- `Dictionary(Of Integer, Long)` returns the grouped totals to reports and Views.

Implemented algorithms:

- Linear Search
- Bubble Sort
- Expense Grouping
- Budget Calculation
- Survival Calculation

## Team Members

Member| GitHub Branch
Mikey| "dev/mikey"
Mapalo| "dev/mapalo"
Lopez| "dev/lopez"
Tejada| "dev/tejada"
Felix| "dev/felix"

## Documentation

Refer to the ""docs/"" (docs/README.md) directory for project planning and technical documentation.

## Build and Run

From the repository root, restore and build the application with:

```sh
dotnet restore WalletSurvivalManagement/WalletSurvivalManagement.slnx
dotnet build WalletSurvivalManagement/WalletSurvivalManagement.slnx
dotnet run --project WalletSurvivalManagement/WalletSurvivalManagement.vbproj
```

Run the isolated audit harness with:

```sh
dotnet run --project WalletSurvivalManagement.Tests/WalletSurvivalManagement.Tests.vbproj
```

The audit harness sets `WALLET_SURVIVAL_DB_DIR` to a test-only folder before initialization. It does not read or delete the application's database.

The application stores `WalletSurvival.db` in the current user's application data folder, so rebuilding or moving the project does not change its normal database location. An existing database in the older `bin/Debug/net10.0/Database` location is copied once when the new location is first initialized; the original file is left untouched. To use a separate database intentionally, set `WALLET_SURVIVAL_DB_DIR` to a directory before launching.

### Running in Termux on Android

Android shared storage (`/storage/emulated/0`) does not allow generated apphosts or native SQLite libraries to execute/map reliably. Keep the source in shared storage if desired, but build and run a copy in Termux's private home directory. The Android runtime identifier selects the Bionic-compatible SQLite library and `UseAppHost=false` launches the managed DLL through `dotnet`:

```sh
mkdir -p ~/projects
cp -a /storage/emulated/0/ACODE/WalletSurvivalManagement ~/projects/WalletSurvivalManagement
cd ~/projects/WalletSurvivalManagement/WalletSurvivalManagement
dotnet restore WalletSurvivalManagement.vbproj -p:RuntimeIdentifier=android-arm64
dotnet build WalletSurvivalManagement.vbproj -p:RuntimeIdentifier=android-arm64 -p:UseAppHost=false
dotnet run --no-build --project WalletSurvivalManagement.vbproj -p:RuntimeIdentifier=android-arm64 -p:UseAppHost=false
```

If you previously used the shared-storage build and already have a database there, copy `WalletSurvivalManagement/bin/Debug/net10.0/Database/WalletSurvival.db` into Termux's `LocalApplicationData/WalletSurvivalManagement/Database/WalletSurvival.db` before the first private-storage run. The app migrates an old database automatically when the old output folder is present in the copied project; it never overwrites a database already at the new location.

On the Termux runtime used for verification, `LocalApplicationData` resolved under `$HOME`, so the database was stored at `$HOME/WalletSurvivalManagement/Database/WalletSurvival.db`.

## Project Status

Current Stage: Functional console application with SQLite persistence, menu controllers, service and repository layers, reports, and a separate audit harness.

This project is developed for academic purposes.
