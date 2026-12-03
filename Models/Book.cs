namespace BookCollection.Models;

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Pages { get; set; }
    public double Price { get; set; }
    public int GenreId { get; set; }
}

public class BookWithGenre
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Pages { get; set; }
    public double Price { get; set; }
    public string GenreName { get; set; } = string.Empty;
}

public class GenreSummary
{
    public string GenreName { get; set; } = string.Empty;
    public int BookCount { get; set; }
    public double TotalPrice { get; set; }
    public double AveragePrice { get; set; }
}