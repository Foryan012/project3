using System;
using System.Collections.Generic;
using Dapper;
using Microsoft.Data.Sqlite;
using BookCollection.Models;

namespace BookCollection.Repositories;

public class BookRepository
{
    private readonly string _databasePath;

    private static readonly Dictionary<string, string> SortColumns = new()
    {
        ["title"]  = "b.Title",
        ["author"] = "b.Author",
        ["year"]   = "b.Year",
        ["pages"]  = "b.Pages",
        ["price"]  = "b.Price",
        ["genre"]  = "g.Name"
    };

    public BookRepository(string dbPath)
    {
        _databasePath = dbPath;
    }

    private SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection("Data Source=" + _databasePath);
        connection.CreateFunction(
            "cins",
            (string a, string b) =>
                string.Equals(a, b, StringComparison.OrdinalIgnoreCase));
        connection.CreateFunction(
            "ccontains",
            (string a, string b) =>
                a != null && b != null && a.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0);
        return connection;
    }

    public IEnumerable<BookWithGenre> GetAll(string columnKey, bool ascending)
    {
        string column = SortColumns.ContainsKey(columnKey) ? SortColumns[columnKey] : SortColumns["title"];
        string direction = ascending ? "ASC" : "DESC";

        string sql =
            "SELECT b.Id, b.Title, b.Author, b.Year, b.Pages, b.Price, g.Name AS GenreName " +
            "FROM Books b " +
            "INNER JOIN Genres g ON g.Id = b.GenreId " +
            "ORDER BY " + column + " " + direction;

        using var connection = CreateConnection();
        return connection.Query<BookWithGenre>(sql);
    }

    public IEnumerable<BookWithGenre> GetByGenre(string genreName)
    {
        const string sql =
            "SELECT b.Id, b.Title, b.Author, b.Year, b.Pages, b.Price, g.Name AS GenreName " +
            "FROM Books b " +
            "INNER JOIN Genres g ON g.Id = b.GenreId " +
            "WHERE cins(g.Name, @GenreName) " +
            "ORDER BY b.Title ASC";

        using var connection = CreateConnection();
        return connection.Query<BookWithGenre>(sql, new { GenreName = genreName });
    }

    public IEnumerable<BookWithGenre> SearchByTitle(string substring)
    {
        const string sql =
            "SELECT b.Id, b.Title, b.Author, b.Year, b.Pages, b.Price, g.Name AS GenreName " +
            "FROM Books b " +
            "INNER JOIN Genres g ON g.Id = b.GenreId " +
            "WHERE ccontains(b.Title, @Substring) " +
            "ORDER BY b.Title ASC";

        using var connection = CreateConnection();
        return connection.Query<BookWithGenre>(sql, new { Substring = substring });
    }

    public IEnumerable<Genre> GetAllGenres()
    {
        using var connection = CreateConnection();
        return connection.Query<Genre>("SELECT Id, Name FROM Genres ORDER BY Name ASC");
    }

    public IEnumerable<GenreSummary> GetSummary()
    {
        const string sql =
            "SELECT g.Name AS GenreName, " +
            "COUNT(b.Id) AS BookCount, " +
            "ROUND(SUM(b.Price), 2) AS TotalPrice, " +
            "ROUND(AVG(b.Price), 2) AS AveragePrice " +
            "FROM Genres g " +
            "LEFT JOIN Books b ON b.GenreId = g.Id " +
            "GROUP BY g.Id, g.Name " +
            "ORDER BY BookCount DESC, g.Name ASC";

        using var connection = CreateConnection();
        return connection.Query<GenreSummary>(sql);
    }

    public bool GenreExists(string genreName)
    {
        const string sql = "SELECT 1 FROM Genres WHERE cins(Name, @GenreName)";

        using var connection = CreateConnection();
        return connection.QuerySingleOrDefault<int?>(sql, new { GenreName = genreName }).HasValue;
    }
}