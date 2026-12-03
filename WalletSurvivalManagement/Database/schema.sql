-- =====================================================================
-- Wallet Survival Management System - SQLite schema
-- Location: WalletSurvivalManagement/Database/schema.sql
--
-- Safe to run more than once (IF NOT EXISTS / INSERT OR IGNORE).
--
-- Conventions
--   * Money is stored as INTEGER centavos (PHP 150.75 -> 15075), never REAL.
--     Column names end in "Centavos" so the unit is always obvious.
--   * Dates are TEXT in 'yyyy-MM-dd' format (sorts correctly as text).
--   * Type is TEXT: 'Income' or 'Expense' (matches Transaction.Type constants).
-- =====================================================================

PRAGMA foreign_keys = ON;

-- ---------------------------------------------------------------------
-- Wallets  <->  Models/Wallet.vb
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Wallets (
    WalletId        INTEGER PRIMARY KEY AUTOINCREMENT,
    Name            TEXT    NOT NULL,
    BalanceCentavos INTEGER NOT NULL DEFAULT 0
);

-- ---------------------------------------------------------------------
-- Categories  <->  Models/Category.vb
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Categories (
    CategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
    Name       TEXT    NOT NULL,
    Type       TEXT    NOT NULL CHECK (Type IN ('Income', 'Expense')),
    UNIQUE (Name, Type)
);

-- ---------------------------------------------------------------------
-- Transactions (income AND expenses)  <->  Models/Transaction.vb
-- Deleting a wallet deletes its transactions.
-- A category that still has transactions cannot be deleted.
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Transactions (
    TransactionId   INTEGER PRIMARY KEY AUTOINCREMENT,
    WalletId        INTEGER NOT NULL,
    CategoryId      INTEGER NOT NULL,
    Type            TEXT    NOT NULL CHECK (Type IN ('Income', 'Expense')),
    AmountCentavos  INTEGER NOT NULL CHECK (AmountCentavos > 0),
    Description     TEXT    NOT NULL DEFAULT '',
    TransactionDate TEXT    NOT NULL,
    FOREIGN KEY (WalletId)   REFERENCES Wallets (WalletId)      ON DELETE CASCADE,
    FOREIGN KEY (CategoryId) REFERENCES Categories (CategoryId) ON DELETE RESTRICT
);

-- ---------------------------------------------------------------------
-- Budgets (one limit per category per month)  <->  Models/Budget.vb
-- The amount already spent is NOT stored; it is calculated from Transactions.
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Budgets (
    BudgetId      INTEGER PRIMARY KEY AUTOINCREMENT,
    CategoryId    INTEGER NOT NULL,
    LimitCentavos INTEGER NOT NULL CHECK (LimitCentavos > 0),
    BudgetMonth   INTEGER NOT NULL CHECK (BudgetMonth BETWEEN 1 AND 12),
    BudgetYear    INTEGER NOT NULL,
    UNIQUE (CategoryId, BudgetMonth, BudgetYear),
    FOREIGN KEY (CategoryId) REFERENCES Categories (CategoryId) ON DELETE CASCADE
);

-- ---------------------------------------------------------------------
-- SavingsGoals  <->  Models/SavingsGoal.vb
-- SavedCentavos is the running total of contributions.
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS SavingsGoals (
    GoalId         INTEGER PRIMARY KEY AUTOINCREMENT,
    Name           TEXT    NOT NULL,
    TargetCentavos INTEGER NOT NULL CHECK (TargetCentavos > 0),
    SavedCentavos  INTEGER NOT NULL DEFAULT 0 CHECK (SavedCentavos >= 0)
);

-- ---------------------------------------------------------------------
-- Default categories (so the app is usable on first run)
-- "Savings" is meant for money moved into a savings goal.
-- ---------------------------------------------------------------------
INSERT OR IGNORE INTO Categories (Name, Type) VALUES
    ('Salary',        'Income'),
    ('Allowance',     'Income'),
    ('Business',      'Income'),
    ('Gift',          'Income'),
    ('Other',         'Income'),
    ('Food',          'Expense'),
    ('Transportation','Expense'),
    ('Bills',         'Expense'),
    ('Shopping',      'Expense'),
    ('Entertainment', 'Expense'),
    ('Health',        'Expense'),
    ('Education',     'Expense'),
    ('Savings',       'Expense'),
    ('Other',         'Expense');
