# Technical Analysis Tab — Implementation Plan & Strategy Specification

> **Target App:** `FundamentalScreener` (.NET 10 WPF + WinUI / `WPF-UI`, Clean Architecture)  
> **Data Source:** Yahoo Finance Chart Endpoint (`https://query1.finance.yahoo.com/v8/finance/chart/{SYMBOL}.NS`)  
> **Scope:** Planning document only (no code changes made yet).

---

## 1. Goals & User Workflow

Combine **Fundamental Analysis** (*what* to buy) with **Technical Analysis** (*when* to buy, *how much* to size, and *when* to exit) inside a single desktop workflow:

1. **Save Stocks from Fundamental Analysis to Watchlist:** On the **Stock Screener** or **Stock Details** tab, click **Add to Watchlist** (or star) on any fundamentally strong stock to persist it locally (`%LocalAppData%\FundamentalScreener\watchlist.json`).
2. **Apply Any TA Strategy to Any Selected Stock:** On the **Technical Analysis** tab, pick any stock from your saved **Watchlist** (or enter an ad-hoc NSE/BSE symbol) and test **any** of the 6 readymade strategies (**Swing**, **Short-Term**, or **Long-Term**) against it—with a clear rule-by-rule pass/fail checklist.
3. **Interactive Charts & Indicator Panels:** Render Candlestick + Moving Averages (`20 EMA`, `50 SMA`, `200 SMA`), Bollinger Bands, Volume, `RSI(14)`, and `MACD(12, 26, 9)` using **`ScottPlot.WPF`** styled in WinUI Dark theme.
4. **Actionable Trade Plan:** Show exact `ATR(14)`, `Volume Ratio`, **Suggested Stop-Loss**, `2R`/`3R` targets, and a built-in **1% Risk Position Size Calculator**.
5. **Fast & Polite:** Cache OHLCV responses locally for **6 hours** (`%LocalAppData%\FundamentalScreener\ta-cache\`) with a **Refresh** button to bypass cache.

---

## 2. Clean Architecture Mapping

All new code follows the inward dependency rule (`Domain` ← `Application` ← `Infrastructure` ← `Presentation.Wpf`):

| Layer | New Files / Components | Responsibility |
|---|---|---|
| **Domain** | `Entities/TechnicalAnalysis.cs`<br>`ValueObjects/OhlcvBar.cs`<br>`ValueObjects/TechnicalIndicators.cs`<br>`ValueObjects/TechnicalSignal.cs`<br>`Enums/TradingHorizon.cs`<br>`Enums/TechnicalStrategyType.cs`<br>`Services/TechnicalIndicatorService.cs`<br>`Services/TechnicalStrategyEvaluator.cs` | Pure math (`EMA`, `SMA`, `RSI`, `MACD`, `ATR`, `Bollinger Bands`) and deterministic strategy signal evaluation. Zero HTTP or UI dependencies. |
| **Application** | `Abstractions/IYahooFinanceClient.cs`<br>`Abstractions/ITechnicalCache.cs`<br>`Abstractions/IWatchlistStore.cs`<br>`Features/Watchlist/WatchlistHandlers.cs`<br>`Features/Technicals/RunTechnicalScanQuery.cs`<br>`Features/Technicals/RunTechnicalScanHandler.cs`<br>`Features/Technicals/TechnicalResultDto.cs`<br>`Features/Technicals/GetTechnicalStrategiesQuery.cs` | Manages the user's saved FA Watchlist, orchestrates 6h cache lookup → Yahoo Finance fetch → indicator calculation → all-strategy evaluation (`Result<T>`, `CancellationToken`). |
| **Infrastructure** | `ExternalServices/YahooFinanceClient.cs`<br>`ExternalServices/YahooFinanceOptions.cs`<br>`Files/JsonFileTechnicalCache.cs`<br>`Files/JsonWatchlistStore.cs` | Typed `HttpClient` calling Yahoo Finance Chart v8 JSON API (`.NS` with `.BO` fallback), 6-hour JSON technical cache, and local JSON Watchlist persistence. |
| **Presentation.Wpf** | `Views/TechnicalAnalysisPage.xaml(.cs)`<br>`Views/Controls/TechnicalChartControl.xaml(.cs)`<br>`ViewModels/TechnicalAnalysisViewModel.cs`<br>Update `ScreenerPage`, `StockDetailPage`, `MainWindow.xaml`, `App.xaml.cs` | **Add to Watchlist** action on Screener/Details; left-panel **Technical Analysis** tab (`DataTrending24` icon) with Watchlist grid, any-strategy switcher + rule checklist, `ScottPlot` chart, and Position Size Calculator. |
| **Tests** | `Domain.Tests/TechnicalIndicatorServiceTests.cs`<br>`Domain.Tests/TechnicalStrategyEvaluatorTests.cs`<br>`Application.Tests/RunTechnicalScanHandlerTests.cs` | Unit tests for indicator math, strategy triggers, and 6-hour caching. |

---

## 3. Yahoo Finance Chart Endpoint Integration (`Infrastructure`)

### Endpoint & Parameters
```text
GET https://query1.finance.yahoo.com/v8/finance/chart/{SYMBOL}.NS?range=2y&interval=1d
```
- **Why `range=2y&interval=1d`:** Returns ~490 daily candles—enough to compute `200 SMA` **and** measure the `200 SMA` slope over the past 20–50 trading days, plus `52-Week High/Low`.
- **Exchange Fallback:** Try `{SYMBOL}.NS` (NSE) first; if HTTP `404` or empty `result`, fallback to `{SYMBOL}.BO` (BSE).
- **Required Header:** Standard browser `User-Agent` (e.g., `Mozilla/5.0 ...`) configured on the typed `HttpClient` via `IHttpClientFactory`.
- **Response Parsing (`System.Text.Json`):**
  - Read `chart.result[0].timestamp[]` and `chart.result[0].indicators.quote[0]` (`open[]`, `high[]`, `low[]`, `close[]`, `volume[]`).
  - Filter out null candle entries (holidays/halt days).
  - If `< 200` valid bars exist (newly listed IPOs), compute short-term indicators (`20 EMA`, `50 SMA`, `RSI`, `ATR`) and leave `200 SMA` as `null` (rendered as `NA`).
- **Rate Limiting & Caching:**
  - Respect a polite `250ms` delay between batch symbol requests.
  - Cache parsed `OhlcvBar[]` (or computed `TechnicalResultDto`) by `{SYMBOL}|{RANGE}` for **6 hours**.

---

## 4. Technical Indicators Specification (`Domain`)

All calculations run in `TechnicalIndicatorService` on chronologically sorted daily `OhlcvBar` records:

| Indicator | Formula / Parameters | Purpose |
|---|---|---|
| **`20 EMA`** | `EMA(close, 20)` | Short-term momentum & swing pullback/trail line |
| **`50 SMA`** | `SMA(close, 50)` | Institutional medium-term trend & positional trail line |
| **`200 SMA`** | `SMA(close, 200)` | Long-term Stage 2 bull/bear filter |
| **`200 SMA Slope`** | `(SMA200[today] - SMA200[20d ago]) / SMA200[20d ago] * 100` | Confirms `200 SMA` is flat or rising (`>= 0%`) |
| **`RSI (14)`** | Wilder's smoothed `RSI(14)` | Momentum health (`40–55` pullback support, `>75` overbought) |
| **`MACD (12, 26, 9)`** | `EMA(12) - EMA(26)`, Signal `EMA(9)`, Histogram | Momentum crossover confirmation |
| **`ATR (14)`** | Wilder's smoothed `True Range(14)` | Volatility-adjusted Stop-Loss (`1.5× ATR` or `2× ATR`) |
| **`Bollinger Bands`** | `20 SMA ± 2 × StdDev(20)` & Bandwidth `(Upper - Lower) / Middle` | Detects tight volatility squeezes (`VCP`) |
| **`Volume Ratio`** | `Latest Volume / SMA(Volume, 20)` | Confirms institutional participation (`>= 1.5×`) |
| **`52W High / Low`** | `Max(High, 252d)` & `Min(Low, 252d)` | Measures proximity to 52-week high (`<= 25%` off high) |

---

## 5. Readymade Proven Strategies (`TechnicalStrategyEvaluator`)

The tab will ship with **6 proven, rule-based strategies** grouped across three investment horizons:

### A. Swing Trading (3 Days – 3 Weeks)

#### 1. `Swing: 20-EMA Pullback in Uptrend`
- **Market Condition:** Stock is in a healthy uptrend, temporarily cooling off on low volume.
- **Entry Rules (All must pass):**
  1. `Price > 50 SMA` and `50 SMA > 200 SMA`
  2. Price is within **`-2%` to `+3%` of `20 EMA`** (touching/pulling back to dynamic support)
  3. `RSI (14)` is between **`40` and `58`** (reset from overbought, holding bullish support)
  4. Latest candle closes green (`Close > Open`) or above prior day's high
- **Stop-Loss:** `Min(Recent 5-day Swing Low, Price - 1.5 × ATR(14))`
- **Exit / Target:** Book 50% at **`2R`**, trail remaining with a **daily close below `20 EMA`**.

#### 2. `Swing: Volatility Squeeze Breakout (Bollinger / VCP)`
- **Market Condition:** Price has coiled tightly for weeks and breaks out on institutional volume.
- **Entry Rules:**
  1. `Price > 200 SMA`
  2. 20-day `Bollinger Bandwidth` is in the **lowest 20th percentile** of the past 120 trading days (or `ATR / Price < 2.5%`)
  3. Today's `Close` breaks above the **20-day High** (and is `< 5%` above the pivot—no chasing)
  4. `Volume Ratio >= 1.5×` the 20-day average volume
- **Stop-Loss:** `Price - 1.5 × ATR(14)` (or below the consolidation base low)
- **Exit / Target:** Partial book at **`2R–3R`**, trail remainder below **`20 EMA`**.

---

### B. Short-Term Positional (3 Weeks – 3 Months)

#### 3. `Short-Term: Stage 2 Trend Template (Weinstein / Minervini)`
- **Market Condition:** Institutional accumulation phase with all major moving averages aligned.
- **Entry Rules:**
  1. `Price > 50 SMA > 200 SMA`
  2. `200 SMA Slope >= 0%` (flat or rising over last 20 trading days)
  3. `Price` is within **`25%` of 52-Week High** (`DistFrom52WHigh >= -25%`)
  4. `RSI (14)` between **`50` and `72`** (strong momentum, not yet parabolic)
  5. `Dist from 50 SMA <= 15%` (not overly extended)
- **Stop-Loss:** `Price - 2.0 × ATR(14)` (or `2%` below `50 SMA`)
- **Exit / Target:** Trail with **`50 SMA`**—exit on **2 consecutive closes below `50 SMA`** on above-average volume.

#### 4. `Short-Term: 50-SMA Bounce + MACD Bullish Turn`
- **Market Condition:** Medium-term dip into institutional `50 SMA` support where momentum turns back up.
- **Entry Rules:**
  1. `Price > 200 SMA`
  2. Price is within **`-2%` to `+3.5%` of `50 SMA`**
  3. `MACD Line > Signal Line` (or `MACD Histogram` turned positive within last 3 days)
  4. `RSI (14)` between **`42` and `62`**
- **Stop-Loss:** `3%` below `50 SMA` (or `1.5 × ATR(14)`)
- **Exit / Target:** Trail below **`50 SMA`**; book 33% if `RSI > 75` or `> 25%` above `50 SMA`.

---

### C. Long-Term Investment (3+ Months – Multi-Year)

#### 5. `Long-Term: Quality Compounder + Stage 2 Timing (FA + TA Hybrid)`
- **Market Condition:** Combines fundamental conviction from your Screener.in run with Stage 2 technical health.
- **Entry Rules:**
  1. Fundamental `CompositeScore >= 65` (Grade `B+` or higher from Stock Screener)
  2. `Price > 200 SMA` and `50 SMA > 200 SMA` (never catch falling knives)
  3. `Dist from 50 SMA` between **`-5%` and `+15%`** (reasonable entry zone)
  4. `RSI (14) <= 72`
- **Stop-Loss / Invalidation:** Weekly/daily breakdown below **`200 SMA`** (or fundamental thesis break).
- **Exit / Target:** Hold as core compounder while `Price > 200 SMA` and fundamentals remain intact; trim if `P/E > 2×` historical median.

#### 6. `Long-Term: 200-SMA Reclaim (Turnaround / Value Accumulation)`
- **Market Condition:** Quality stock recovering from a multi-month correction and reclaiming its long-term trend.
- **Entry Rules:**
  1. `Price > 200 SMA` today, after having traded below `200 SMA` within the last 30–60 trading days
  2. `Price` is within **`0%` to `+6%` above `200 SMA`** (fresh reclaim, not extended)
  3. `RSI (14) >= 50` and `Volume Ratio >= 1.2×`
- **Stop-Loss:** `Price - 2.0 × ATR(14)` (just below `200 SMA`)
- **Exit / Target:** Scale in 2 tranches (50% on reclaim, 50% on higher-low confirmation); trail long-term below **`200 SMA`**.

---

## 6. Watchlist Workflow (Fundamental Analysis → Technical Analysis)

No rigid 1-to-1 strategy coupling—you curate your own watchlist from Fundamental Analysis and test **any** technical strategy on any stock:

1. **Save from Fundamental Screener / Stock Details:**
   - On `ScreenerPage` (action bar / row button) and `StockDetailPage` header, add a **Save to Watchlist** (`Bookmark24` / `Star24`) toggle button.
   - Saved items store `{ Symbol, Name, FundamentalScore, Grade, AddedAtUtc }` in `%LocalAppData%\FundamentalScreener\watchlist.json` via `IWatchlistStore` (`JsonWatchlistStore`).
2. **Load in Technical Analysis Tab:**
   - The **Technical Analysis** tab automatically displays your saved **Watchlist** (plus an optional **Ad-Hoc Symbol** input box to inspect any NSE/BSE ticker without saving it, and a **Remove from Watchlist** button).
3. **Evaluate Any Strategy on Any Selected Stock:**
   - Clicking a stock in the Watchlist computes **all 6 strategies** in `TechnicalStrategyEvaluator` simultaneously.
   - You can switch the **Active Strategy** dropdown (`Swing: 20-EMA Pullback`, `Swing: Bollinger/VCP Breakout`, `Short-Term: Stage 2 Trend`, `Short-Term: 50-SMA Bounce + MACD`, `Long-Term: Quality + Stage 2`, `Long-Term: 200-SMA Reclaim`) at any time—the UI immediately updates:
     - **Signal Badge:** `PASS` (all rules met), `NEAR` (1 rule away / watch), or `FAIL`
     - **Rule-by-Rule Checklist:** e.g. `[✓] Price > 200 SMA`, `[✓] 50 SMA > 200 SMA`, `[✗] RSI 74 > 58 (wait for pullback)`
     - **Chart Stop-Loss & 2R/3R Target Lines** + **Position Size Calculator** tailored to that strategy's stop-loss!

---

## 7. UI Components for Charts & Technical Indicators (`Presentation.Wpf`)

### Library Choice: `ScottPlot.WPF` (v5.x, MIT License)
- Native WPF `WpfPlot` control backed by SkiaSharp—fast rendering for 500+ candlesticks, smooth zoom/pan, dark-theme compatible, and zero licensing issues.

### Layout Structure (`TechnicalAnalysisPage.xaml`)

1. **Top Control Card (`ui:Card`):**
   - **Horizon Filter:** `All Horizons` | `Swing (Days–Weeks)` | `Short-Term (Weeks–3M)` | `Long-Term (3M+)`
   - **Active TA Strategy `ComboBox`:** Pick any of the 6 readymade strategies to apply to the selected stock (or filter the Watchlist).
   - **Ad-Hoc Symbol Input:** Quick `ui:TextBox` (`e.g. TCS`) + `Analyze` button for one-off lookups.
   - **Action Bar:** `Scan Watchlist` (Primary), `Refresh (Bypass 6h Cache)`, `Remove Selected`, `Cancel`, `ProgressRing`, `Export CSV`.

2. **Main Split Workspace (`Grid` — Left: Saved Watchlist, Right: Chart + Indicators + Strategy Trade Plan):**

   - **Left Pane (`ui:DataGrid` with `TargetNullValue=NA` & Acronym Tooltips):**
     - Columns: `Symbol`, `Name`, `FA Score`, `Price (₹)`, `Stage`, `Best Signal`, `Active Strategy`, `RSI(14)`, `Vol Ratio`.
     - Selecting any row updates the **Chart**, **Indicator Cards**, **Strategy Rule Checklist**, and **Position Size Calculator** on the right.

   - **Right Pane (3 Stacked Cards inside a `ScrollViewer`):**

     1. **Technical Indicator KPI Strip (`ui:Card` + `UniformGrid`):**
        - **Stage Badge (`ui:InfoBadge`):** e.g., `Stage 2 Uptrend` (Green), `200-SMA Reclaim` (Cyan), `Consolidating` (Amber), `Stage 4 Avoid` (Red).
        - **Indicator Cards:** `20 EMA`, `50 SMA`, `200 SMA`, `RSI (14)`, `MACD / Signal`, `ATR (14)`, `Vol Ratio`, `52W High %` (each with column/label tooltip).

     2. **Interactive Multi-Panel Chart (`TechnicalChartControl.xaml` using `ScottPlot:WpfPlot`):**
        - **Chart Toolbar:**
          - Timeframe range pills: `1M` | `3M` | `6M` | `1Y` | `2Y`
          - Overlay toggles (`ui:ToggleSwitch` / `CheckBox`): `20 EMA`, `50 SMA`, `200 SMA`, `Bollinger Bands`, `Stop & Target Lines`
          - Oscillator switcher: `RSI (14)` | `MACD (12, 26, 9)`
        - **Panel 1 — Price & Overlays (60% height):**
          - Daily **Candlestick** series (Emerald green bullish / Coral red bearish)
          - Smooth overlay lines: `20 EMA` (Cyan), `50 SMA` (Amber), `200 SMA` (Violet), optional `Bollinger Bands` (translucent band)
          - Horizontal dashed lines for **`Stop-Loss`** (Red) and **`2R` / `3R` Targets** (Green)
          - Interactive **Crosshair** displaying exact `Date`, `O/H/L/C`, and `Volume` in a compact HUD bar
        - **Panel 2 — Volume (15% height):**
          - Color-coded Volume bars + `20-Day Volume MA` overlay line
        - **Panel 3 — Momentum Oscillator (25% height):**
          - **`RSI (14)` mode:** Purple RSI line with dashed reference lines at `70` (Overbought), `50` (Midline), `40` (Uptrend Support), and `30` (Oversold)
          - **`MACD` mode:** `MACD` line (Cyan), `Signal` line (Amber), and positive/negative `Histogram` bars

     3. **Trade Plan & 1% Risk Position Size Calculator (`ui:Card`):**
        - Inputs: `Portfolio Capital (₹)` (default `10,00,000`), `Risk per Trade (%)` (default `1.0%`).
        - Live Outputs: **Recommended Shares**, **Capital Required (₹)**, **% of Portfolio**, **Stop-Loss (₹)**, **2R Target (₹)**, **3R Target (₹)**, plus the selected strategy's **Entry / Exit Rules**.

---

## 8. Phased Rollout Checklist

1. **Phase 1 — Domain & Unit Tests:** Add `OhlcvBar`, `TechnicalIndicators`, `TechnicalIndicatorService`, `TechnicalStrategyEvaluator`, and verify `EMA`, `SMA`, `RSI`, `ATR`, `MACD`, `Bollinger`, and all 6 strategies with deterministic xUnit tests.
2. **Phase 2 — Infrastructure & Caching:** Implement `YahooFinanceClient` (`.NS` + `.BO` fallback) and `JsonFileTechnicalCache` (6-hour TTL) + `RunTechnicalScanHandler` tests.
3. **Phase 3 — Watchlist, Chart Control & Presentation Tab:** Add `ScottPlot.WPF`, `JsonWatchlistStore` + **Add to Watchlist** buttons on `ScreenerPage`/`StockDetailPage`, `TechnicalChartControl`, `TechnicalAnalysisPage`, `TechnicalAnalysisViewModel`, Position Size Calculator, acronym tooltips, and wire into `MainWindow.xaml` + `App.xaml.cs`.
4. **Phase 4 — Release:** Bump version, run full `dotnet build` & `dotnet test`, and tag the new release on GitHub.
