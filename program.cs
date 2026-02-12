using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;

namespace CsvProcessor;

class Program
{
    
    private static readonly string InputDir = "input";
    private static readonly string OutputDir = "output";
    private static readonly string AutosafeDir = "autosafe";

    private static readonly Regex LatinRegex = new(@"[A-Za-z0-9]+(?:[ \t\-\./][A-Za-z0-9]+)*", RegexOptions.Compiled);

    private static List<string[]> _currentRows = new();
    private static string _delimiter = ";";
    private static string _inputName = "";
    private static bool _isEnabled = false;

    static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        EnsureDirs();

        Console.CancelKeyPress += (s, e) =>
        {
            e.Cancel = true;
            Console.WriteLine("\n\n[!] ПРЕРВАНО! СОХРАНЯЮ ПРОГРЕСС...");
            AutosaveNow("CTRL_C");
            Environment.Exit(0);
        };

        Console.WriteLine(new string('=', 50));
        Console.WriteLine("       CSV TRANSLATOR & REPLACER (C#) by wanyakek");
        Console.WriteLine(new string('=', 50));

        Console.Write(" > ИМЯ ФАЙЛА: ");
        _inputName = Console.ReadLine()?.Trim() ?? "";
        string inputPath = Path.Combine(InputDir, _inputName);

        if (!File.Exists(inputPath))
        {
            Console.WriteLine($" [!] ОШИБКА: ФАЙЛ {inputPath} НЕ НАЙДЕН.");
            return;
        }

        Console.WriteLine("\n [1] РЕЖИМ ПЕРЕВОДА\n [2] РЕЖИМ ЗАМЕНЫ");
        Console.Write(" > ВЫБОР [1]: ");
        string mode = Console.ReadLine() == "2" ? "replace" : "translate";

        Console.Write(" > РАЗДЕЛИТЕЛЬ (, ИЛИ ;) [AUTO]: ");
        string delimInput = Console.ReadLine() ?? "";

        List<(string src, string dst)> replacements = new();
        string targetLang = "";

        if (mode == "translate")
        {
            Console.Write(" > ЯЗЫК (uk, en, ru): ");
            targetLang = Console.ReadLine()?.Trim() ?? "en";
        }
        else
        {
            Console.WriteLine(" > ВВОДИТЕ ЗАМЕНЫ (ЧТО=НА ЧТО). ПУСТАЯ СТРОКА - ЗАПУСК.");
            while (true)
            {
                Console.Write("   + ");
                string line = Console.ReadLine() ?? "";
                if (string.IsNullOrWhiteSpace(line)) break;

                if (line.Contains('='))
                {
                    var parts = line.Split('=', 2);
                    replacements.Add((parts[0].Trim(), parts[1].Trim()));
                }
                else
                {
                    Console.Write($"     ЗАМЕНИТЬ '{line}' НА: ");
                    string repTo = Console.ReadLine() ?? "";
                    replacements.Add((line.Trim(), repTo.Trim()));
                }
            }
        }

        
        _delimiter = (delimInput == "," || delimInput == ";") ? delimInput : DetectDelimiter(inputPath);
        var rows = ReadCsv(inputPath, _delimiter);
        int total = rows.Count;
        _isEnabled = true;

        DateTime startTime = DateTime.Now;
        int totalReplaces = 0;

        Console.WriteLine($"\n[СТАРТ] ОБРАБОТКА {total} СТРОК...");
        Console.WriteLine(new string('-', 50));

        for (int i = 0; i < total; i++)
        {
            string[] row = rows[i];
            for (int col = 0; col < row.Length; col++)
            {
                if (string.IsNullOrWhiteSpace(row[col])) continue;

                if (mode == "translate")
                {
                    if (row[col].Any(char.IsLetter))
                    {
                        var matches = LatinRegex.Matches(row[col]);
                        string temp = row[col];
                        
                       
                        for (int m = 0; m < matches.Count; m++)
                            temp = temp.Replace(matches[m].Value, $"{{{m}}}");

                        string translated = await TranslateText(temp, targetLang);
                        
                     
                        for (int m = 0; m < matches.Count; m++)
                            translated = translated.Replace($"{{{m}}}", matches[m].Value);

                        row[col] = translated;
                    }
                }
                else
                {
                    foreach (var (src, dst) in replacements)
                    {
                        if (row[col].Contains(src, StringComparison.OrdinalIgnoreCase))
                        {
                            row[col] = Regex.Replace(row[col], Regex.Escape(src), dst, RegexOptions.IgnoreCase);
                            totalReplaces++;
                        }
                    }
                }
            }

            _currentRows.Add(row);

            if ((i + 1) % 10 == 0 || i + 1 == total)
            {
                var elapsed = DateTime.Now - startTime;
                double speed = (i + 1) / elapsed.TotalSeconds;
                var eta = speed > 0 ? TimeSpan.FromSeconds((total - (i + 1)) / speed).ToString(@"hh\:mm\:ss") : "...";
                Console.Write($"\r ПРОГРЕСС: {i + 1}/{total} | ЗАМЕН: {totalReplaces} | ETA: {eta}   ");
            }
        }

        WriteCsv(Path.Combine(OutputDir, _inputName), _currentRows, _delimiter);

        Console.WriteLine($"\n\n[ГОТОВО] ФАЙЛ: {OutputDir}/{_inputName}");
        Console.WriteLine($"[ИНФО] ВСЕГО ИЗМЕНЕНИЙ: {totalReplaces}");
        Console.WriteLine(new string('=', 50));
    }

    static void EnsureDirs()
    {
        Directory.CreateDirectory(InputDir);
        Directory.CreateDirectory(OutputDir);
        Directory.CreateDirectory(AutosafeDir);
    }

    static string DetectDelimiter(string path)
    {
        using var reader = new StreamReader(path);
        string? line = reader.ReadLine();
        if (line == null) return ";";
        return line.Count(c => c == ';') >= line.Count(c => c == ',') ? ";" : ",";
    }

    static async Task<string> TranslateText(string text, string targetLang)
    {
        try
        {

            string url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl={targetLang}&dt=t&q={Uri.EscapeDataString(text)}";
            using var client = new HttpClient();
            var response = await client.GetStringAsync(url);
            
  
            var match = Regex.Match(response, "^\\s*\\[\\s*\\[\\s*\\[\\s*\"(.*?)\"\\s*,\\s*\"(.*?)\"");
            return match.Success ? Regex.Unescape(match.Groups[1].Value) : text;
        }
        catch
        {
            return text;
        }
    }

    static List<string[]> ReadCsv(string path, string delimiter)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter,
            HasHeaderRecord = false,
            MissingFieldFound = null,
            BadDataFound = null
        };

        using var reader = new StreamReader(path, Encoding.UTF8);
        using var csv = new CsvReader(reader, config);
        var records = new List<string[]>();
        while (csv.Read())
        {
            records.Add(csv.Context.Parser.Record ?? Array.Empty<string>());
        }
        return records;
    }

    static void WriteCsv(string path, List<string[]> rows, string delimiter)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture) { Delimiter = delimiter };
        using var writer = new StreamWriter(path, false, Encoding.UTF8);
        using var csv = new CsvWriter(writer, config);
        foreach (var row in rows)
        {
            foreach (var cell in row) csv.WriteField(cell);
            csv.NextRecord();
        }
    }

    static void AutosaveNow(string reason)
    {
        if (!_isEnabled) return;
        string ts = DateTime.Now.ToString("HHmmss");
        string path = Path.Combine(AutosafeDir, $"as_{reason}_{ts}_{_inputName}");
        WriteCsv(path, _currentRows, _delimiter);
    }
}