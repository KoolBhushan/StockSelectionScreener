# Trade Journal & Portfolio Tracking — Implementation Plan

> **Branch:** `feature/trade-journal-portfolio`  
> **Stack:** Current **WPF (.NET 10 + WPF-UI + ScottPlot)** + **Yahoo Finance** (`IYahooFinanceClient` / `ITechnicalCache`) + **SQLite** (`Microsoft.Data.Sqlite`)  
> **Cost & Auth:** ₹0/month, zero broker login required — tailored for **Swing & Positional** trading against your per-strategy Fundamental Watchlists.

---

## 0. UI Framework Decision: Current WPF vs. Avalonia Free Tier

**Decision:** Stay on **WPF (.NET 10 + WPF-UI + ScottPlot)** for this feature; do **not** migrate to Avalonia Free Tier right now.

| Criterion | Current WPF (.NET 10 + WPF-UI) | Avalonia Free Tier (MIT Core, $0) |
|---|---|---|
| **Cost** | $0 (MIT / Free) | $0 (MIT Core), but **Pro Tier (€899/yr)** gates `TreeDataGrid`, Markdown Viewer, & Pro Charts |
| **Trade Journal Grids** | Built-in `ui:DataGrid` already themed with gradient row highlighting | Basic `DataGrid` works, but flagship `TreeDataGrid` (great for grouped entry + partial exit rows) requires Pro |
| **Charts (`ScottPlot`)** | `ScottPlot.WPF` already integrated & working | `ScottPlot.Avalonia` is free, but offers no advantage over `ScottPlot.WPF` on Windows |
| **Markdown Guides** | Already working across 3 tabs (`Fundamental`, `Technical`, `Acronyms`) | Official Avalonia Markdown Viewer is Pro-only (would need a community package) |
| **Cross-Platform** | Windows only | Windows, macOS, Linux |

**Why this works well long-term:** Because `FundamentalScreener.Domain`, `FundamentalScreener.Application`, and `FundamentalScreener.Infrastructure` (including `journal.db` via `Microsoft.Data.Sqlite`) are pure cross-platform `.NET 10` libraries, if macOS/Linux support is ever needed later, an Avalonia UI project can be added alongside WPF with zero changes to the Trade Journal core.

---

## 1. Goals & Core Capabilities

1. **Log Actual Entries & Position Sizes**
   - 1-click **"Log Trade"** directly from the `TechnicalAnalysisPage` **1% Risk Position Sizer** (pre-filled with `Symbol`, `WatchlistName`, `TechnicalStrategy`, `EntryPrice`, `Quantity`, `InitialStopLoss`, `Target2R`, `Target3R`, and Fundamental Score/Grade).
   - Manual entry support for trades not opened from the Position Sizer.
2. **Track Partial Exits, Full Exits & Stop-Loss Hits**
   - Supports scaling out (e.g., selling 50% at `2R` and trailing the remaining 50% on `20 EMA`), full exits, and stop-loss hits (`InitialStopLossHit` / `TrailingStop`).
   - Tracks brokerage + STT/charges per exit leg.
3. **Live Unrealized P&L & Stop-Loss Breach Alerts (via Yahoo Finance)**
   - Joins open positions with cached/refreshed **Yahoo Finance** CMP (`IYahooFinanceClient` + `ITechnicalCache`) so you see live Unrealized P&L (₹ & %) and immediate visual alerts whenever `CMP <= CurrentStopLoss`.
4. **Portfolio KPIs & Strategy Attribution**
   - Tracks Capital Deployed, Open Risk (₹ & % of portfolio), Realized P&L, Unrealized P&L, Win Rate %, Profit Factor, Average R-Multiple, and **which Fundamental Watchlist + Technical Strategy combination actually performs best**.

---

## 2. Database Schema (`journal.db` via `Microsoft.Data.Sqlite`)

Stored at `%LocalAppData%\FundamentalScreener\journal.db` with `PRAGMA journal_mode=WAL` and `PRAGMA foreign_keys=ON`.

```sql
CREATE TABLE IF NOT EXISTS Trades (
    Id                      TEXT PRIMARY KEY,
    Symbol                  TEXT NOT NULL,
    CompanyName             TEXT NOT NULL,
    WatchlistName           TEXT NOT NULL,
    TechnicalStrategy       INTEGER NOT NULL,
    EntryDateUtc            TEXT NOT NULL,
    EntryPrice              REAL NOT NULL,
    Quantity                INTEGER NOT NULL,
    InitialStopLoss         REAL NOT NULL,
    CurrentStopLoss         REAL NOT NULL,
    Target2R                REAL NULL,
    Target3R                REAL NULL,
    FundamentalScoreAtEntry REAL NULL,
    GradeAtEntry            TEXT NULL,
    EntryNotes              TEXT NULL,
    Status                  INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS TradeExits (
    Id          TEXT PRIMARY KEY,
    TradeId     TEXT NOT NULL,
    ExitDateUtc TEXT NOT NULL,
    ExitPrice   REAL NOT NULL,
    Quantity    INTEGER NOT NULL,
    Reason      INTEGER NOT NULL,
    Charges     REAL NOT NULL DEFAULT 0,
    Notes       TEXT NULL,
    FOREIGN KEY (TradeId) REFERENCES Trades(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_Trades_Symbol ON Trades(Symbol);
CREATE INDEX IF NOT EXISTS IX_Trades_Status ON Trades(Status);
CREATE INDEX IF NOT EXISTS IX_Trades_EntryDateUtc ON Trades(EntryDateUtc);
```

---

## 3. Phased Implementation Plan

### Phase 1: Domain Entities, Enums, Analytics Service & Unit Tests
- **Files to add in `FundamentalScreener.Domain`:**
  - `Enums/TradeStatus.cs`: `Open`, `PartiallyClosed`, `Closed`, `StoppedOut`
  - `Enums/ExitReason.cs`: `Target2R`, `Target3R`, `TrailingStop`, `InitialStopLossHit`, `ManualExit`, `FundamentalExit`
  - `Entities/TradeEntry.cs` & `Entities/TradeExit.cs`
  - `ValueObjects/TradeMetrics.cs` & `ValueObjects/PortfolioSummary.cs` (including `StrategyAttributionRow`)
  - `Services/TradeAnalyticsService.cs`:
    - Pure calculations for `RemainingQuantity`, `RealizedPnL`, `UnrealizedPnL`, `InitialRisk`, `RealizedRMultiple`, `IsStopLossHit`, `WinRatePct`, `ProfitFactor`, `AverageRMultiple`, and strategy attribution.
- **Tests (`FundamentalScreener.Domain.Tests`):**
  - `TradeAnalyticsServiceTests.cs`: Full exits, partial 2R + trailing stop exits, stop-loss hits, brokerage/charges deduction, zero-risk edge cases, and portfolio win-rate/profit-factor math.
- **Commit:** `Domain: add trade journal entities, analytics service, and unit tests`

### Phase 2: Application Ports, CQRS Handlers & SQLite Infrastructure
- **Files to add in `FundamentalScreener.Application`:**
  - `Abstractions/ITradeJournalStore.cs`
  - `Features/Journal/LogTradeEntryHandler.cs`
  - `Features/Journal/LogTradeExitHandler.cs`
  - `Features/Journal/UpdateTrailingStopHandler.cs`
  - `Features/Journal/GetPortfolioSummaryHandler.cs` (merges open trades with `ITechnicalCache` / `IYahooFinanceClient` latest CMP)
  - `Features/Journal/DeleteTradeHandler.cs`
- **Files to add/update in `FundamentalScreener.Infrastructure`:**
  - Add `Microsoft.Data.Sqlite` NuGet package to `FundamentalScreener.Infrastructure.csproj`.
  - `Files/SqliteTradeJournalStore.cs` implementing `ITradeJournalStore`.
  - Register `ITradeJournalStore` as singleton in `DependencyInjection.cs`.
- **Tests (`FundamentalScreener.Application.Tests`):**
  - `TradeJournalHandlersTests.cs`: Entry validation, partial exit quantity guard, automatic `StoppedOut` transition, trailing stop updates, and `SqliteTradeJournalStore` round-trip persistence test.
- **Commit:** `Application & Infrastructure: add trade journal handlers and SQLite store`

### Phase 3: Technical Analysis "Log Trade" Integration
- **Files to update in `FundamentalScreener.Presentation.Wpf`:**
  - `ViewModels/TechnicalAnalysisViewModel.cs`: Add `LogTradeCommand` pre-populated from `SelectedStock`, `SelectedWatchlistName`, `SelectedStrategy`, `ActiveEvaluation` (`SuggestedStopLoss`, `Target2R`, `Target3R`), and `RecommendedShares`.
  - `Views/TechnicalAnalysisPage.xaml`: Add a **"Log Trade"** primary/secondary gradient button inside the **1% Risk Position Sizer** card and a lightweight confirmation/edit dialog so you can adjust actual fill price, quantity, or notes before saving.
- **Commit:** `Presentation: add 1-click Log Trade from Technical Analysis position sizer`

### Phase 4: `Trade Journal` Tab UI (`TradeJournalPage.xaml` + `TradeJournalViewModel`)
- **Files to add/update in `FundamentalScreener.Presentation.Wpf`:**
  - `Views/TradeJournalPage.xaml` & `TradeJournalPage.xaml.cs`
  - `ViewModels/TradeJournalViewModel.cs`
  - Register page/viewmodel in `App.xaml.cs` and add **"Trade Journal"** navigation item in `MainWindow.xaml`.
- **UI Features (matching existing dark navy-slate gradient theme):**
  - **6-Tile KPI Strip:** `Deployed Capital`, `Open Risk (₹ / %)`, `Unrealized P&L`, `Realized P&L`, `Win Rate & Avg R`, `Profit Factor`.
  - **Filter & Action Toolbar:** Filter by `Status` (`All`, `Open`, `Partially Closed`, `Closed`, `Stopped Out`), `Strategy Watchlist`, `Technical Strategy`, symbol search, and **`Refresh Live CMP`** (uses Yahoo Finance).
  - **Trades Grid:** Score/P&L gradient row highlighting, flagging any open trade where `CMP <= CurrentStopLoss` in soft coral-red with a 1-click **"Record Stop-Loss Exit"** action.
  - **Action Modals:** `Log Exit / Partial Exit` (defaults to 50% or 100% remaining qty) and `Update Trailing Stop`, plus double-click to open the stock in `Technical Analysis` or `Stock Details`.
- **Commit:** `Presentation: add Trade Journal and Portfolio Tracking page`

### Phase 5: Equity Curve, Strategy Attribution & CSV Export
- **Features:**
  - Add a **Cumulative Realized P&L Equity Curve** and **Strategy Attribution** panel using `ScottPlot.WPF` on `TradeJournalPage.xaml`.
  - Add **Export Journal CSV** reusing `IFileSaveDialogService` for tax/year-end review.
- **Commit:** `Presentation: add Trade Journal equity curve, strategy attribution, and CSV export`

---

## 4. Verification Checklist (Per Phase)
- `dotnet build --configuration Release` — 0 warnings, 0 errors.
- `dotnet test --configuration Release --no-build` — all Domain & Application tests passing.
- Clean, logical commits per phase on `feature/trade-journal-portfolio`, ready for PR into `main` once complete.
