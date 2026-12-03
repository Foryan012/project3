using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BookCollection.Models;
using BookCollection.Repositories;

namespace BookCollection;

internal static class Program
{
    private const string DbFileName = "books.db";

    private static BookRepository _repository = null!;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        try
        {
            string dbPath = Path.Combine(AppContext.BaseDirectory, DbFileName);
            DatabaseInitializer.EnsureDatabase(dbPath);
            _repository = new BookRepository(dbPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Не удалось инициализировать базу данных: " + ex.Message);
            return 1;
        }

        ShowMainMenu();
        return 0;
    }

    private static void ClearScreen()
    {
        if (!Console.IsOutputRedirected)
            Console.Clear();
    }

    private static void ShowMainMenu()
    {
        while (true)
        {
            ClearScreen();
            Console.WriteLine("========== КОЛЛЕКЦИЯ КНИГ ==========");
            Console.WriteLine("1. Полный список книг (с жанром)");
            Console.WriteLine("2. Сортировка по полю");
            Console.WriteLine("3. Фильтр по жанру");
            Console.WriteLine("4. Поиск по названию");
            Console.WriteLine("5. Сводка по жанрам");
            Console.WriteLine("6. Выход");
            Console.Write("Выберите пункт: ");

            string? input = Console.ReadLine();
            if (input is null)
            {
                Console.WriteLine("До свидания!");
                return;
            }

            switch (input.Trim())
            {
                case "1": HandleFullList(); break;
                case "2": HandleSorting(); break;
                case "3": HandleFilter(); break;
                case "4": HandleSearch(); break;
                case "5": HandleSummary(); break;
                case "6": Console.WriteLine("До свидания!"); return;
                default: ShowMessage("Неверный пункт меню. Нажмите Enter."); break;
            }
        }
    }

    private static void HandleFullList()
    {
        var books = _repository.GetAll("title", ascending: true);
        PrintBooks(books, "Полный список книг");
        AskToExport(books, "full_list");
    }

    private static void HandleSorting()
    {
        string[] fields = { "title", "author", "year", "pages", "price", "genre" };
        Console.WriteLine("Поле сортировки:");
        Console.WriteLine("  1. Название   2. Автор   3. Год   4. Страницы   5. Цена   6. Жанр");
        Console.Write("Выберите (1-6): ");
        string? fieldInput = Console.ReadLine()?.Trim();
        if (!int.TryParse(fieldInput, out int fieldIndex) || fieldIndex < 1 || fieldIndex > fields.Length)
        {
            ShowMessage("Неверное поле сортировки.");
            return;
        }

        Console.Write("Порядок: 1 - по возрастанию, 2 - по убыванию: ");
        string? dirInput = Console.ReadLine()?.Trim();
        if (dirInput != "1" && dirInput != "2")
        {
            ShowMessage("Неверное направление сортировки.");
            return;
        }

        bool ascending = dirInput == "1";
        var books = _repository.GetAll(fields[fieldIndex - 1], ascending).ToList();
        PrintBooks(books, $"Сортировка по {fields[fieldIndex - 1]} ({(ascending ? "возр." : "убыв.")})");
        AskToExport(books, "sorted");
    }

    private static void HandleFilter()
    {
        var genres = _repository.GetAllGenres().ToList();
        Console.WriteLine("Доступные жанры: " + string.Join(", ", genres.Select(g => g.Name)));
        Console.Write("Введите жанр для фильтра: ");
        string? genre = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(genre))
        {
            ShowMessage("Пустое значение. Фильтр отменён.");
            return;
        }

        if (!_repository.GenreExists(genre))
        {
            ShowMessage($"Жанр \"{genre}\" не найден.");
            return;
        }

        var books = _repository.GetByGenre(genre).ToList();
        PrintBooks(books, $"Книги жанра \"{genre}\"");
        AskToExport(books, "filter_" + genre);
    }

    private static void HandleSearch()
    {
        Console.Write("Введите подстроку для поиска по названию: ");
        string? substring = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(substring))
        {
            ShowMessage("Пустое значение. Поиск отменён.");
            return;
        }

        var books = _repository.SearchByTitle(substring).ToList();
        PrintBooks(books, $"Поиск по названию \"{substring}\"");
        AskToExport(books, "search_" + substring);
    }

    private static void HandleSummary()
    {
        var summary = _repository.GetSummary().ToList();

        ClearScreen();
        Console.WriteLine("========== СВОДКА ПО ЖАНРАМ ==========");
        if (summary.Count == 0)
        {
            Console.WriteLine("Нет данных для сводки.");
        }
        else
        {
            Console.WriteLine($"{"Жанр",-24} {"Книг",5} {"Сумма, руб",12} {"Средняя, руб",12}");
            Console.WriteLine(new string('-', 55));
            foreach (var s in summary)
            {
                Console.WriteLine($"{s.GenreName,-24} {s.BookCount,5} {s.TotalPrice,12:F2} {s.AveragePrice,12:F2}");
            }
            var total = summary.Sum(s => s.BookCount);
            Console.WriteLine(new string('-', 55));
            Console.WriteLine($"Всего жанров: {summary.Count}, всего книг: {total}");
        }
        AskToExport(summary, "summary");
    }

    private static void PrintBooks(IEnumerable<BookWithGenre>? books, string title)
    {
        ClearScreen();
        Console.WriteLine($"========== {title} ==========");
        var list = books?.ToList() ?? new List<BookWithGenre>();

        if (list.Count == 0)
        {
            Console.WriteLine("Записей не найдено.");
            return;
        }

        string[] headers = { "Id", "Название", "Автор", "Год", "Стр.", "Цена", "Жанр" };
        var rows = list.Select(b => new[]
        {
            b.Id.ToString(),
            b.Title,
            b.Author,
            b.Year.ToString(),
            b.Pages.ToString(),
            b.Price.ToString("F2", CultureInfo.InvariantCulture),
            b.GenreName
        }).ToList();

        int[] widths = new int[headers.Length];
        for (int i = 0; i < headers.Length; i++)
        {
            widths[i] = headers[i].Length;
            foreach (var row in rows)
                if (row[i].Length > widths[i])
                    widths[i] = row[i].Length;
        }

        string separator = "+" + string.Join("+", widths.Select(w => new string('-', w + 2))) + "+";

        void PrintRow(string[] cells)
        {
            Console.Write("|");
            for (int i = 0; i < cells.Length; i++)
                Console.Write($" {cells[i].PadRight(widths[i])} |");
            Console.WriteLine();
        }

        Console.WriteLine(separator);
        PrintRow(headers);
        Console.WriteLine(separator);
        foreach (var row in rows)
            PrintRow(row);
        Console.WriteLine(separator);
        Console.WriteLine($"Всего записей: {list.Count}");
    }

    private static void AskToExport<T>(IEnumerable<T> items, string defaultName)
    {
        Console.Write("Экспортировать результат в файл (y/n)? ");
        string? answer = Console.ReadLine()?.Trim();
        if (answer is not ("y" or "Y" or "да" or "Да" or "д" or "Д" or "yes"))
            return;

        string safe = string.Concat(defaultName.Where(char.IsLetterOrDigit)).Trim();
        if (safe.Length == 0) safe = "result";
        string fileName = $"{safe}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        string filePath = Path.Combine(AppContext.BaseDirectory, fileName);

        try
        {
            ExportToCsv(filePath, items);
            ShowMessage($"Сохранено в: {filePath}");
        }
        catch (Exception ex)
        {
            ShowMessage("Ошибка при сохранении: " + ex.Message);
        }
    }

    private static void ExportToCsv<T>(string path, IEnumerable<T> items)
    {
        var properties = typeof(T).GetProperties();
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        writer.WriteLine(string.Join(";", properties.Select(p => p.Name)));

        foreach (var item in items)
        {
            var values = properties.Select(p =>
            {
                object? v = p.GetValue(item);
                string s = v?.ToString() ?? string.Empty;
                return s.Contains(';') ? $"\"{s}\"" : s;
            });
            writer.WriteLine(string.Join(";", values));
        }
    }

    private static void ShowMessage(string message)
    {
        Console.WriteLine();
        Console.WriteLine(message);
        Console.WriteLine("Нажмите Enter, чтобы продолжить...");
        Console.ReadLine();
    }
}