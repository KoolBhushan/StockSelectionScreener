# FundamentalScreener — Indian Stock Fundamental Analysis (.NET 10 WPF + WinUI)

A modern Windows desktop application for screening, scoring, and analysing Indian equities from **Screener.in**, built with **.NET 10**, **WPF**, **WPF-UI (WinUI 3 Fluent Design)**, **CommunityToolkit.Mvvm**, and **Clean Architecture**.

> **Disclaimer:** This software is intended for educational and research purposes only—**not** SEBI-registered investment advice.

---

## Features

- **5 Built-In Indian Market Strategies:**
  - **Quality Compounder** (`MCap > ₹5,000 Cr`, `ROE/ROCE > 18%`, `D/E < 0.3`, `Pledge < 5%`, `P/E < 50`)
  - **High Growth** (`5Y Sales > 15%`, `5Y Profit > 18%`, `ROE/ROCE > 15%`)
  - **Deep Value** (`P/E < 15`, `P/B < 2`, `Div Yield > 1.5%`, `D/E < 0.5`)
  - **Dividend Yield** (`Div Yield > 2%`, `ROE > 12%`, `D/E < 0.5`)
  - **All-Rounder** (balanced growth, profitability, valuation, and governance)
- **Custom Strategy Presets:** Save, select, and delete your own Screener.in queries (persisted locally in `%LocalAppData%\FundamentalScreener\custom_strategies.json`).
- **6-Dimension Fundamental Scoring (0–100 + Grade `A+` to `D`):**
  - Growth, Profitability, Valuation, Balance Sheet, Cash Flow (`5Y CFO/PAT`), and Governance (`Promoter %` & `Pledge %`).
- **Optional Company-Page Enrichment:** Automatically fetches `5Y CFO/PAT`, `Promoter Holding %`, `Pledged %`, `Latest Quarter PAT`, and Screener.in `Pros`/`Cons` for top-ranked stocks and re-ranks without dropping remaining rows.
- **Interactive Column Tooltips:** Hover over any column header to view its plain-English definition loaded from `investing-acronyms-cheatsheet.md`.
- **Technical Analysis Tab & Watchlist (Yahoo Finance + `ScottPlot.WPF`):**
  - Save stocks from **Stock Screener** or **Stock Details** to your local Watchlist (`%LocalAppData%\FundamentalScreener\watchlist.json`), or analyze any ad-hoc NSE/BSE symbol.
  - Fetch daily OHLCV history via Yahoo Finance Chart API (`.NS` with `.BO` fallback) with **6-hour local caching**.
  - Evaluate **6 readymade strategies** on any selected stock (**Swing**: 20-EMA Pullback, Volatility Squeeze Breakout; **Short-Term**: Stage 2 Trend Template, 50-SMA Bounce + MACD; **Long-Term**: Quality + Stage 2 Hybrid, 200-SMA Reclaim) with a rule-by-rule checklist.
  - Interactive **Candlestick + Moving Averages (`20 EMA`, `50 SMA`, `200 SMA`, Bollinger Bands, Stop/Target lines) + `RSI(14)` / `MACD` / `Volume` charts** and a **1% Risk Position Size Calculator**.
- **Built-In Markdown Guides:** Dedicated left-panel tabs rendering Fundamental Analysis, Technical Analysis, and Acronyms Cheat Sheet guides natively in dark Fluent theme.
- **CSV Export:** Export full ranked results with one click.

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
├── .github/workflows/dotnet.yml
├── src/
│   ├── FundamentalScreener.Domain/            # Entities, ValueObjects, Enums, FundamentalScoringService (net10.0)
│   ├── FundamentalScreener.Application/       # Use-case handlers, Result<T>, ports (net10.0)
│   ├── FundamentalScreener.Infrastructure/    # Screener.in HttpClient adapter, CSV exporter, JSON preset store (net10.0)
│   └── FundamentalScreener.Presentation.Wpf/  # WinUI 3 (WPF-UI) Views, MVVM ViewModels, Generic Host (net10.0-windows)
└── tests/
    ├── FundamentalScreener.Domain.Tests/      # xUnit domain scoring tests
    └── FundamentalScreener.Application.Tests/ # xUnit handler, preset, and tooltip parser tests
```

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
