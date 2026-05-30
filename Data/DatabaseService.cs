using System.IO;
using Microsoft.Data.Sqlite;
using ExpenseTracker.Models;

namespace ExpenseTracker.Data;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ExpenseTracker");
        Directory.CreateDirectory(folder);
        var dbPath = Path.Combine(folder, "expenses.db");
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Expenses (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Category    TEXT    NOT NULL,
                Amount      REAL    NOT NULL,
                Date        TEXT    NOT NULL,
                Description TEXT    NOT NULL DEFAULT ''
            )";
        cmd.ExecuteNonQuery();
    }

    public List<Expense> GetAll()
    {
        var list = new List<Expense>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Category, Amount, Date, Description FROM Expenses ORDER BY Date DESC";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(Map(reader));
        return list;
    }

    public void Add(Expense e)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Expenses (Category, Amount, Date, Description) VALUES ($c,$a,$d,$desc)";
        cmd.Parameters.AddWithValue("$c", e.Category);
        cmd.Parameters.AddWithValue("$a", (double)e.Amount);
        cmd.Parameters.AddWithValue("$d", e.Date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$desc", e.Description);
        cmd.ExecuteNonQuery();
    }

    public void Update(Expense e)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Expenses SET Category=$c, Amount=$a, Date=$d, Description=$desc WHERE Id=$id";
        cmd.Parameters.AddWithValue("$c", e.Category);
        cmd.Parameters.AddWithValue("$a", (double)e.Amount);
        cmd.Parameters.AddWithValue("$d", e.Date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$desc", e.Description);
        cmd.Parameters.AddWithValue("$id", e.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Expenses WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    private static Expense Map(SqliteDataReader r) => new()
    {
        Id          = r.GetInt32(0),
        Category    = r.GetString(1),
        Amount      = (decimal)r.GetDouble(2),
        Date        = DateTime.Parse(r.GetString(3)),
        Description = r.IsDBNull(4) ? "" : r.GetString(4)
    };
}
