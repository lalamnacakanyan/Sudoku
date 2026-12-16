using ClassicSudoku.Core.Models;
using SQLite;

namespace ClassicSudoku.Services.Local;

public class DatabaseService
{
    private SQLiteAsyncConnection? _connection;
    private const string DbName = "sudoku.db3";

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_connection != null)
        {
            return _connection;
        }

        try
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, DbName);

            // If database file exists and is corrupted, remove it
            if (File.Exists(dbPath))
            {
                try
                {
                    var testConnection = new SQLiteAsyncConnection(dbPath);
                    await testConnection.ExecuteAsync("SELECT 1");
                }
                catch
                {
                    // Database is corrupted, delete it
                    File.Delete(dbPath);
                }
            }

            _connection = new SQLiteAsyncConnection(dbPath);
            await _connection.CreateTableAsync<PuzzleRecord>();
            await _connection.CreateTableAsync<GameResult>();
            await _connection.CreateTableAsync<AppSettingRecord>();
            await EnsureGameResultScoreColumnAsync(_connection);
            return _connection;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database initialization error: {ex}");
            throw;
        }
    }

    private static async Task EnsureGameResultScoreColumnAsync(SQLiteAsyncConnection connection)
    {
        try
        {
            await connection.ExecuteAsync("ALTER TABLE GameResults ADD COLUMN Score INTEGER NOT NULL DEFAULT 0");
        }
        catch (SQLiteException ex) when (ex.Message.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase))
        {
            // Column already exists in an upgraded database.
        }
    }
}
