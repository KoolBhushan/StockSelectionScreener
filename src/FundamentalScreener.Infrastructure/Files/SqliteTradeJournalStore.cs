// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Globalization;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using Microsoft.Data.Sqlite;

namespace FundamentalScreener.Infrastructure.Files;

/// <summary>
/// Persists trade journal entries and partial/full exits in a local SQLite database
/// (<c>%LocalAppData%\FundamentalScreener\journal.db</c>).
/// </summary>
public sealed class SqliteTradeJournalStore : ITradeJournalStore
{
    private readonly string _connectionString;
    private readonly string _dbPath;
    private readonly SemaphoreSlim _initGate = new(1, 1);
    private bool _initialized;

    public SqliteTradeJournalStore(string? dbPath = null)
    {
        _dbPath = string.IsNullOrWhiteSpace(dbPath)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FundamentalScreener",
                "journal.db")
            : dbPath;

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString();
    }

    public async Task<IReadOnlyList<TradeEntry>> GetAllAsync(CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var conn = await OpenConnectionAsync(cancellationToken);
        var exitsByTrade = await LoadExitsByTradeAsync(conn, null, cancellationToken);

        const string sql = """
            SELECT Id, Symbol, CompanyName, WatchlistName, TechnicalStrategy,
                   EntryDateUtc, EntryPrice, Quantity, InitialStopLoss, CurrentStopLoss,
                   Target2R, Target3R, FundamentalScoreAtEntry, GradeAtEntry, EntryNotes, Status
            FROM Trades
            ORDER BY EntryDateUtc DESC;
            """;

        await using var cmd = new SqliteCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        var results = new List<TradeEntry>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var id = Guid.Parse(reader.GetString(0));
            var exits = exitsByTrade.TryGetValue(id, out var list) ? list.AsReadOnly() : (IReadOnlyList<TradeExit>)[];
            results.Add(ReadTradeEntry(reader, id, exits));
        }

        return results.AsReadOnly();
    }

    public async Task<TradeEntry?> GetByIdAsync(Guid tradeId, CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var conn = await OpenConnectionAsync(cancellationToken);
        var exitsByTrade = await LoadExitsByTradeAsync(conn, tradeId, cancellationToken);

        const string sql = """
            SELECT Id, Symbol, CompanyName, WatchlistName, TechnicalStrategy,
                   EntryDateUtc, EntryPrice, Quantity, InitialStopLoss, CurrentStopLoss,
                   Target2R, Target3R, FundamentalScoreAtEntry, GradeAtEntry, EntryNotes, Status
            FROM Trades
            WHERE Id = $id;
            """;

        await using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.AddWithValue("$id", tradeId.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        var exits = exitsByTrade.TryGetValue(tradeId, out var list) ? list.AsReadOnly() : (IReadOnlyList<TradeExit>)[];
        return ReadTradeEntry(reader, tradeId, exits);
    }

    public async Task AddTradeAsync(TradeEntry trade, CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var conn = await OpenConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO Trades (
                Id, Symbol, CompanyName, WatchlistName, TechnicalStrategy,
                EntryDateUtc, EntryPrice, Quantity, InitialStopLoss, CurrentStopLoss,
                Target2R, Target3R, FundamentalScoreAtEntry, GradeAtEntry, EntryNotes, Status
            ) VALUES (
                $id, $symbol, $companyName, $watchlistName, $technicalStrategy,
                $entryDateUtc, $entryPrice, $quantity, $initialStopLoss, $currentStopLoss,
                $target2R, $target3R, $fundamentalScore, $grade, $entryNotes, $status
            );
            """;

        await using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.AddWithValue("$id", trade.Id.ToString());
        cmd.Parameters.AddWithValue("$symbol", trade.Symbol);
        cmd.Parameters.AddWithValue("$companyName", trade.CompanyName);
        cmd.Parameters.AddWithValue("$watchlistName", trade.WatchlistName);
        cmd.Parameters.AddWithValue("$technicalStrategy", (int)trade.TechnicalStrategy);
        cmd.Parameters.AddWithValue("$entryDateUtc", trade.EntryDateUtc.ToString("O", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$entryPrice", (double)trade.EntryPrice);
        cmd.Parameters.AddWithValue("$quantity", trade.Quantity);
        cmd.Parameters.AddWithValue("$initialStopLoss", (double)trade.InitialStopLoss);
        cmd.Parameters.AddWithValue("$currentStopLoss", (double)trade.CurrentStopLoss);
        cmd.Parameters.AddWithValue("$target2R", trade.Target2R.HasValue ? (double)trade.Target2R.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$target3R", trade.Target3R.HasValue ? (double)trade.Target3R.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$fundamentalScore", trade.FundamentalScoreAtEntry.HasValue ? (double)trade.FundamentalScoreAtEntry.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$grade", (object?)trade.GradeAtEntry ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$entryNotes", (object?)trade.EntryNotes ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$status", (int)trade.Status);

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateStopAndStatusAsync(
        Guid tradeId,
        decimal currentStopLoss,
        TradeStatus status,
        CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var conn = await OpenConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE Trades
            SET CurrentStopLoss = $stop, Status = $status
            WHERE Id = $id;
            """;

        await using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.AddWithValue("$id", tradeId.ToString());
        cmd.Parameters.AddWithValue("$stop", (double)currentStopLoss);
        cmd.Parameters.AddWithValue("$status", (int)status);

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task AddExitAsync(TradeExit exit, TradeStatus updatedStatus, CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var conn = await OpenConnectionAsync(cancellationToken);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(cancellationToken);

        const string insertExitSql = """
            INSERT INTO TradeExits (Id, TradeId, ExitDateUtc, ExitPrice, Quantity, Reason, Charges, Notes)
            VALUES ($id, $tradeId, $exitDateUtc, $exitPrice, $quantity, $reason, $charges, $notes);
            """;

        await using (var insertCmd = new SqliteCommand(insertExitSql, conn, tx))
        {
            insertCmd.Parameters.AddWithValue("$id", exit.Id.ToString());
            insertCmd.Parameters.AddWithValue("$tradeId", exit.TradeId.ToString());
            insertCmd.Parameters.AddWithValue("$exitDateUtc", exit.ExitDateUtc.ToString("O", CultureInfo.InvariantCulture));
            insertCmd.Parameters.AddWithValue("$exitPrice", (double)exit.ExitPrice);
            insertCmd.Parameters.AddWithValue("$quantity", exit.Quantity);
            insertCmd.Parameters.AddWithValue("$reason", (int)exit.Reason);
            insertCmd.Parameters.AddWithValue("$charges", (double)exit.Charges);
            insertCmd.Parameters.AddWithValue("$notes", (object?)exit.Notes ?? DBNull.Value);
            await insertCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        const string updateTradeSql = "UPDATE Trades SET Status = $status WHERE Id = $tradeId;";
        await using (var updateCmd = new SqliteCommand(updateTradeSql, conn, tx))
        {
            updateCmd.Parameters.AddWithValue("$status", (int)updatedStatus);
            updateCmd.Parameters.AddWithValue("$tradeId", exit.TradeId.ToString());
            await updateCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        await tx.CommitAsync(cancellationToken);
    }

    public async Task DeleteTradeAsync(Guid tradeId, CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var conn = await OpenConnectionAsync(cancellationToken);
        const string sql = "DELETE FROM Trades WHERE Id = $id;";

        await using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.AddWithValue("$id", tradeId.ToString());
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
            return;

        await _initGate.WaitAsync(cancellationToken);
        try
        {
            if (_initialized)
                return;

            var dir = Path.GetDirectoryName(_dbPath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync(cancellationToken);

            const string schemaSql = """
                PRAGMA journal_mode=WAL;
                PRAGMA foreign_keys=ON;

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
                """;

            await using var cmd = new SqliteCommand(schemaSql, conn);
            await cmd.ExecuteNonQueryAsync(cancellationToken);

            _initialized = true;
        }
        finally
        {
            _initGate.Release();
        }
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var pragma = new SqliteCommand("PRAGMA foreign_keys=ON;", conn);
        await pragma.ExecuteNonQueryAsync(cancellationToken);
        return conn;
    }

    private static async Task<Dictionary<Guid, List<TradeExit>>> LoadExitsByTradeAsync(
        SqliteConnection conn,
        Guid? tradeIdFilter,
        CancellationToken cancellationToken)
    {
        var sql = tradeIdFilter.HasValue
            ? "SELECT Id, TradeId, ExitDateUtc, ExitPrice, Quantity, Reason, Charges, Notes FROM TradeExits WHERE TradeId = $tradeId ORDER BY ExitDateUtc ASC;"
            : "SELECT Id, TradeId, ExitDateUtc, ExitPrice, Quantity, Reason, Charges, Notes FROM TradeExits ORDER BY ExitDateUtc ASC;";

        await using var cmd = new SqliteCommand(sql, conn);
        if (tradeIdFilter.HasValue)
            cmd.Parameters.AddWithValue("$tradeId", tradeIdFilter.Value.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        var map = new Dictionary<Guid, List<TradeExit>>();

        while (await reader.ReadAsync(cancellationToken))
        {
            var exit = new TradeExit(
                Id: Guid.Parse(reader.GetString(0)),
                TradeId: Guid.Parse(reader.GetString(1)),
                ExitDateUtc: DateTimeOffset.Parse(reader.GetString(2), CultureInfo.InvariantCulture),
                ExitPrice: Convert.ToDecimal(reader.GetDouble(3), CultureInfo.InvariantCulture),
                Quantity: reader.GetInt32(4),
                Reason: (ExitReason)reader.GetInt32(5),
                Charges: Convert.ToDecimal(reader.GetDouble(6), CultureInfo.InvariantCulture),
                Notes: reader.IsDBNull(7) ? null : reader.GetString(7));

            if (!map.TryGetValue(exit.TradeId, out var list))
            {
                list = [];
                map[exit.TradeId] = list;
            }

            list.Add(exit);
        }

        return map;
    }

    private static TradeEntry ReadTradeEntry(SqliteDataReader reader, Guid id, IReadOnlyList<TradeExit> exits) =>
        new(
            Id: id,
            Symbol: reader.GetString(1),
            CompanyName: reader.GetString(2),
            WatchlistName: reader.GetString(3),
            TechnicalStrategy: (TechnicalStrategyType)reader.GetInt32(4),
            EntryDateUtc: DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
            EntryPrice: Convert.ToDecimal(reader.GetDouble(6), CultureInfo.InvariantCulture),
            Quantity: reader.GetInt32(7),
            InitialStopLoss: Convert.ToDecimal(reader.GetDouble(8), CultureInfo.InvariantCulture),
            CurrentStopLoss: Convert.ToDecimal(reader.GetDouble(9), CultureInfo.InvariantCulture),
            Target2R: reader.IsDBNull(10) ? null : Convert.ToDecimal(reader.GetDouble(10), CultureInfo.InvariantCulture),
            Target3R: reader.IsDBNull(11) ? null : Convert.ToDecimal(reader.GetDouble(11), CultureInfo.InvariantCulture),
            FundamentalScoreAtEntry: reader.IsDBNull(12) ? null : Convert.ToDecimal(reader.GetDouble(12), CultureInfo.InvariantCulture),
            GradeAtEntry: reader.IsDBNull(13) ? null : reader.GetString(13),
            EntryNotes: reader.IsDBNull(14) ? null : reader.GetString(14),
            Status: (TradeStatus)reader.GetInt32(15),
            Exits: exits);
}
