# FundamentalScreener — Indian Stock Fundamental, Technical & Trade Journal Suite (.NET 10 WPF + WinUI)

A modern Windows desktop application for **fundamental screening** (via **Screener.in**), **technical analysis** (via **Yahoo Finance** + **ScottPlot**), and **trade journal / portfolio tracking** (via **SQLite**) for Indian equities, built with **.NET 10**, **WPF**, **WPF-UI (Fluent Design)**, **CommunityToolkit.Mvvm**, and **Clean Architecture**.

> **Disclaimer:** This software is intended for educational and research purposes only — **not** SEBI-registered investment advice.

---

## Features

### 1. Stock Screener (`Stock Screener` Tab)
- **11 Built-In Fundamental Strategies:**
  - **Quality Compounder** (`MCap > ₹5,000 Cr`, `ROE/ROCE > 18%`, `D/E < 0.3`, `Pledge < 5%`, `P/E < 50`)
  - **High Growth** (`5Y Sales > 15%`, `5Y Profit > 18%`, `ROE/ROCE > 15%`)
  - **Deep Value** (`P/E < 15`, `P/B < 2`, `Div Yield > 1.5%`, `D/E < 0.5`)
  - **Dividend Yield** (`Div Yield > 2%`, `ROE > 12%`, `D/E < 0.5`)
  - **All-Rounder** (balanced growth, profitability, valuation, and governance)
  - **GARP (Growth at Reasonable Price)** (`5Y Sales > 15%`, `5Y Profit > 18%`, `5Y Avg ROCE > 18%`, `0 < PEG < 1.5`, `ICR > 5`, `5Y FCF > 0`)
  - **Coffee Can Compounders** (`10Y Sales > 10%`, `10Y Profit > 12%`, `10Y Avg ROCE > 15%`, `D/E < 0.2`, `Promoter > 50%`, `Pledge = 0`)
  - **Earnings Acceleration** (`YoY Qtr Sales > 15%`, `YoY Qtr Profit > 25%`, `OPM > 12%`, `ROCE > 18%`, `CFO > 0`)
  - **Debt-Free Cash Machines** (`D/E < 0.1`, `5Y FCF > 0`, `ROCE > 22%`, `Promoter > 50%`, `Pledge = 0`)
  - **Anti-Trap Value** (`P/E < 18`, `EV/EBITDA < 11`, `YoY Qtr Profit > 12%`, `5Y Avg ROCE > 14%`, `CFO > 0`)
  - **Emerging Leaders** (`MCap ₹500–15,000 Cr`, `5Y Sales > 18%`, `5Y Profit > 22%`, `ROCE > 20%`, `0 < PEG < 1.5`)
- **Custom Strategy Presets:** Save, select, and delete your own Screener.in queries (persisted locally in `custom_strategies.json`).
- **6-Dimension Fundamental Scoring (0–100 + Grade `A+` to `D`):** Growth, Profitability, Valuation, Balance Sheet, Cash Flow (`5Y CFO/PAT`), and Governance (`Promoter %` & `Pledge %`), with score-based gradient row highlighting.
- **6-Hour Formula Caching:** Caches Screener.in query results locally for 6 hours per formula, with a **Refresh** button to bypass the cache.
- **Optional Company-Page Enrichment:** Fetches `5Y CFO/PAT`, `Promoter Holding %`, `Pledged %`, `Latest Quarter PAT`, and Screener.in `Pros`/`Cons` for top-ranked stocks and re-ranks without dropping remaining rows.
- **Interactive Tooltips & CSV Export:** Hover over any column header for its plain-English definition from `investing-acronyms-cheatsheet.md`, or export ranked results to CSV.

### 2. Stock Details (`Stock Details` Tab)
- **Color-Coded Hero Header:** Highlights company name, sector, symbol, live CMP pill, market cap, composite score, and color-coded Grade badge (`A+` through `D`).
- **About the Company:** Displays the business overview fetched from Screener.in.
- **Visual Score Breakdown & Metrics:** 6 color-coded dimension cards, key financial ratios (`P/E`, `P/B`, `ROCE %`, `Dividend Yield %`, `5Y Sales/Profit CAGR`, `5Y CFO/PAT`, `Promoter %`), and tinted `Screener.in Pros` / `Cons` cards.
- **Watchlist Deep-Linking:** Double-clicking any stock in the Technical Analysis Watchlist opens `Stock Details` and automatically fetches & scores its fundamental metrics if not already loaded.

### 3. Technical Analysis & Per-Strategy Watchlists (`Technical Analysis` Tab)
- **Per-Strategy Watchlists:** Every fundamental strategy (all 11 built-in presets + custom user presets) has its own isolated watchlist (`watchlist.json`, with automatic migration of legacy watchlists). Watchlist rows use the same score-based gradient color coding as the Stock Screener.
- **Yahoo Finance OHLCV + 6-Hour Cache:** Fetches daily OHLCV history (`.NS` with `.BO` fallback) with 6-hour local caching, plus ad-hoc analysis for any NSE/BSE symbol.
- **9 Readymade Technical Strategies** with rule-by-rule pass/fail checklists and `BUY` / `WATCH` / `SELL / AVOID` signals:
  - **Swing:** `20-EMA Pullback`, `Volatility Squeeze Breakout`, `Fibonacci Golden Zone (38.2%-61.8%)`, `RSI Oversold Mean-Reversion`
  - **Short-Term:** `Stage 2 Trend Template`, `50-SMA Bounce + MACD`, `Golden Cross & Momentum`
  - **Long-Term:** `Quality + Stage 2 Hybrid`, `200-SMA Reclaim`
- **Interactive `ScottPlot.WPF` Charts:** Timeframe buttons (`1M`, `3M`, `6M`, `1Y`, `2Y`), toggleable overlays (`20 EMA`, `50 SMA`, `200 SMA`, `Bollinger`, `Fibonacci`, `Stop / Targets`), and lower oscillator selector (`RSI (14)`, `MACD (12,26,9)`, `Volume`).
- **1% Risk Position Sizer + 1-Click Log Trade:** Computes Suggested Stop-Loss, `2R / 3R` targets, Buy Quantity, and Capital Allocation in real time as you type, with an in-place **Log Trade** entry form that saves directly to your Trade Journal.
- **Persistent Preferences:** Automatically saves and restores Portfolio Capital, Risk %, selected Technical Strategy, active Watchlist, and all chart range/indicator toggles (`ta_preferences.json`).

### 4. Trade Journal & Portfolio Tracking (`Trade Journal` Tab)
- **Local SQLite Persistence (`journal.db`):** Stores `Trades` and `TradeExits` with WAL mode (`Microsoft.Data.Sqlite`), requiring ₹0 API fees and no broker login.
- **6-Tile Portfolio KPI Strip:** `Deployed Capital`, `Open Risk`, `Unrealized P&L`, `Realized P&L`, `Win Rate`, and `Profit Factor / Avg R`.
- **Live CMP & Stop-Loss Alerts:** Refreshes latest CMP from Yahoo Finance for open positions, highlights rows at or below `CurrentStopLoss` in soft coral-red, and displays a stop-loss alert banner.
- **Full Trade Lifecycle:** Log manual entries or 1-click entries from Technical Analysis, record **partial or full exits** (with a `50% Qty` shortcut, exit reason, and charges), update **trailing stop-losses**, filter by status/watchlist/symbol, and delete entries.
- **Analytics & Export:** `ScottPlot` **Cumulative Realized P&L Equity Curve**, **Strategy Attribution** table by Fundamental Watchlist, and **CSV Export**.

### 5. Built-In Guides & Settings
- **Markdown Guides:** Dedicated `Fundamental Guide`, `Technical Guide`, and `Acronyms` tabs rendered natively in dark Fluent theme.
- **Settings & Diagnostics:** Manage `SCREENER_USERNAME` / `SCREENER_PASSWORD`, adjust the **Serilog** minimum log level (`Verbose` to `Fatal`) at runtime without restarting, and open the rolling logs folder.

---

## Architecture

The solution follows **Clean Architecture** with strict inward-pointing dependencies:

```text
FundamentalScreener/
├── FundamentalScreener.slnx
├── Directory.Build.props
├── Directory.Packages.props
├── LICENSE
├── .editorconfig
├── .gitignore
├── .github/workflows/
│   ├── dotnet.yml                           # CI build & xUnit test verification
│   └── release.yml                          # Windows release + Velopack/installer artifacts on v* tags
├── docs/
│   └── trade-journal-portfolio-plan.md      # Architecture & phased plan for Trade Journal
├── src/
│   ├── FundamentalScreener.Domain/            # Entities, ValueObjects, Enums, Scoring & Technical/Trade Analytics (net10.0)
│   ├── FundamentalScreener.Application/       # Use-case handlers, Result<T>, ports (net10.0)
│   ├── FundamentalScreener.Infrastructure/    # Screener.in & Yahoo Finance clients, SQLite journal, JSON caches, CSV exporter (net10.0)
│   └── FundamentalScreener.Presentation.Wpf/  # WPF-UI Fluent Views, MVVM ViewModels, ScottPlot controls, Generic Host (net10.0-windows)
└── tests/
    ├── FundamentalScreener.Domain.Tests/      # xUnit domain scoring, technical evaluator, and trade analytics tests
    └── FundamentalScreener.Application.Tests/ # xUnit handler, watchlist, journal, and tooltip parser tests
```

### Local App Data Storage (`%LocalAppData%\FundamentalScreener\`)
- `journal.db` — SQLite Trade Journal (`Trades` and `TradeExits`)
- `watchlist.json` — Per-strategy watchlists
- `custom_strategies.json` — Custom Screener.in strategy presets
- `ta_preferences.json` — Saved Portfolio Capital, Risk %, Strategy, Watchlist, and Chart indicator state
- `screen_cache/` & `technical_cache/` — 6-hour response caches
- `logs/` — Rolling daily Serilog diagnostic logs

---

## Scoring Methodology

| Dimension | Default Weight | Key Inputs |
|---|---:|---|
| **Profitability** | 25% | `ROE %`, `ROCE %`, `OPM %`, `NPM %` |
| **Growth** | 20% | `5Y Sales CAGR`, `5Y Profit CAGR`, operating leverage |
| **Valuation** | 20% | `P/E`, `P/B`, `Dividend Yield %`, `PEG`, `P/E ÷ ROE` |
| **Balance Sheet** | 15% | `Debt/Equity` (or `Debt/Assets` fallback), `Current Ratio`, `ICR` |
| **Cash Flow** | 10% | `5-Year Cumulative CFO / PAT` |
| **Governance** | 10% | `Promoter Holding %`, `Pledged %` |

---

## Getting Started

### Prerequisites
- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### 1. Configure Screener.in Credentials (Optional / Recommended)
Screener.in's `/screen/raw/` endpoint requires an account session. Set user environment variables so credentials are never stored in source files:

```powershell
[System.Environment]::SetEnvironmentVariable("SCREENER_USERNAME", "your_email@example.com", "User")
[System.Environment]::SetEnvironmentVariable("SCREENER_PASSWORD", "your_password", "User")
```

You can also view or update credentials inside the app under **Settings** (bottom-left corner).

### 2. Build & Test

```powershell
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release --no-build
```

### 3. Run the Application

```powershell
dotnet run --project src/FundamentalScreener.Presentation.Wpf
```

---

## Author & License

- **Author:** Bhushan Kamble
- **License:** [MIT License](LICENSE)
