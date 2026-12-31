using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.Tasks;

namespace PriceComparisonAsyncApp
{
    public record Offer(string Shop, string Product, string Category, decimal Price, bool InStock);
    public record WishItem(string Product, decimal MaxPrice);

    internal class Program
    {
        private static List<Offer> _offers = new();

        private static readonly List<WishItem> _wishes = new()
        {
            new("Ноутбук Air 15", 43000m),
            new("Смартфон Pixel 9", 29000m),
            new("Навушники ANC", 4500m),
            new("Монітор OLED", 20000m)
        };

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            bool isRunning = true;
            while (isRunning)
            {
                Console.WriteLine("\n=== ПОРІВНЯННЯ ЦІН В ІНТЕРНЕТ-МАГАЗИНАХ (ВАРІАНТ 1) ===");
                Console.WriteLine("1. Вихід");
                Console.WriteLine("2. Завантажити пропозиції (одночасно)");
                Console.WriteLine("3. Завантажити пропозиції (послідовно)");
                Console.WriteLine("4. Найдешевша пропозиція кожного товару");
                Console.WriteLine("5. Статистика за категоріями");
                Console.WriteLine("6. Пошук у ціновому діапазоні");
                Console.WriteLine("7. Список бажань");
                Console.WriteLine("8. Зберегти звіт (найдешевша пропозиція кожного товару) у JSON");

                int choice = ReadInt("Оберіть пункт (1–8): ", 1, 8);

                isRunning = choice switch
                {
                    1 => false,
                    2 => await HandleLoadAsync(parallel: true),
                    3 => await HandleLoadAsync(parallel: false),
                    4 => HandleCheapestByProduct(),
                    5 => HandleCategoryStats(),
                    6 => HandlePriceRangeSearch(),
                    7 => HandleWishList(),
                    8 => await HandleSaveReportAsync(),
                    _ => true
                };
            }

            Console.WriteLine("Роботу завершено.");
        }

        // =========================================================
        // АСИНХРОННІ ДЖЕРЕЛА ДАНИХ (3 МАГАЗИНИ, 24 ПРОПОЗИЦІЇ РАЗОМ)
        // =========================================================
        static async Task<List<Offer>> LoadTechnoMarketAsync()
        {
            await Task.Delay(1800);
            return new List<Offer>
            {
                new("ТехноМаркет", "Ноутбук Air 15", "Ноутбуки", 42500m, true),
                new("ТехноМаркет", "Ноутбук Pro 16", "Ноутбуки", 68000m, true),
                new("ТехноМаркет", "Ноутбук Office 14", "Ноутбуки", 24000m, false),
                new("ТехноМаркет", "Смартфон Galaxy S", "Смартфони", 34000m, true),
                new("ТехноМаркет", "Смартфон Pixel 9", "Смартфони", 29500m, true),
                new("ТехноМаркет", "Навушники ANC", "Аксесуари", 4600m, true),
                new("ТехноМаркет", "Миша Wireless", "Аксесуари", 1450m, true),
                new("ТехноМаркет", "Монітор OLED", "Аксесуари", 21500m, false)
            };
        }

        static async Task<List<Offer>> LoadCyfraPlusAsync()
        {
            await Task.Delay(1300);
            return new List<Offer>
            {
                new("ЦифраПлюс", "Ноутбук Air 15", "Ноутбуки", 41800m, true),
                new("ЦифраПлюс", "Ноутбук Pro 16", "Ноутбуки", 66500m, false),
                new("ЦифраПлюс", "Смартфон Galaxy S", "Смартфони", 33200m, true),
                new("ЦифраПлюс", "Смартфон Pixel 9", "Смартфони", 28400m, true),
                new("ЦифраПлюс", "Смартфон Budget A", "Смартфони", 9200m, true),
                new("ЦифраПлюс", "Навушники ANC", "Аксесуари", 4350m, false),
                new("ЦифраПлюс", "Павербанк 20K", "Аксесуари", 1850m, true),
                new("ЦифраПлюс", "Монітор OLED", "Аксесуари", 22000m, false)
            };
        }

        static async Task<List<Offer>> LoadElektroSvitAsync()
        {
            await Task.Delay(1000);
            return new List<Offer>
            {
                new("Електросвіт", "Ноутбук Air 15", "Ноутбуки", 43200m, false),
                new("Електросвіт", "Ноутбук Office 14", "Ноутбуки", 23500m, true),
                new("Електросвіт", "Смартфон Pixel 9", "Смартфони", 28900m, true),
                new("Електросвіт", "Смартфон Budget A", "Смартфони", 8950m, true),
                new("Електросвіт", "Навушники ANC", "Аксесуари", 4490m, true),
                new("Електросвіт", "Миша Wireless", "Аксесуари", 1450m, true),
                new("Електросвіт", "Павербанк 20K", "Аксесуари", 1790m, true),
                new("Електросвіт", "Клавіатура Mech", "Аксесуари", 3200m, true)
            };
        }

        // =========================================================
        // ОБРОБНИКИ ПУНКТІВ МЕНЮ
        // =========================================================
        static async Task<bool> HandleLoadAsync(bool parallel)
        {
            string modeName = parallel ? "одночасно (Task.WhenAll)" : "послідовно (await)";
            Console.WriteLine($"Завантаження пропозицій ({modeName})...");

            var sw = Stopwatch.StartNew();
            List<Offer>[] parts;

            if (parallel)
            {
                parts = await Task.WhenAll(
                    LoadTechnoMarketAsync(),
                    LoadCyfraPlusAsync(),
                    LoadElektroSvitAsync());
            }
            else
            {
                parts = new[]
                {
                    await LoadTechnoMarketAsync(),
                    await LoadCyfraPlusAsync(),
                    await LoadElektroSvitAsync()
                };
            }

            sw.Stop();
            _offers = parts.SelectMany(p => p).ToList();

            Console.WriteLine($"Завантажено {_offers.Count} пропозицій за {sw.ElapsedMilliseconds} мс.");
            return true;
        }

        // Пункт 4: Найдешевша пропозиція кожного товару (серед наявних)
        static bool HandleCheapestByProduct()
        {
            if (!HasOffers()) return true;

            var cheapestPerProduct = BuildCheapestReport();

            Console.WriteLine("\n--- Найдешевші пропозиції за товарами ---");
            foreach (var item in cheapestPerProduct)
            {
                if (item.InStock)
                {
                    Console.WriteLine($"{item.Product}: {item.Price:F2} грн ({item.Shop}, {item.Category})");
                }
                else
                {
                    Console.WriteLine($"{item.Product}: немає в наявності ({item.Category})");
                }
            }
            return true;
        }

        // Пункт 5: Статистика за категоріями
        static bool HandleCategoryStats()
        {
            if (!HasOffers()) return true;

            var stats = _offers
                .GroupBy(o => o.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Count = g.Count(),
                    MinPrice = g.Min(o => o.Price),
                    AvgPrice = g.Average(o => o.Price),
                    MaxPrice = g.Max(o => o.Price)
                })
                .OrderBy(s => s.Category);

            Console.WriteLine("\n--- Статистика за категоріями ---");
            foreach (var s in stats)
            {
                Console.WriteLine(
                    $"{s.Category}: {s.Count} проп. | мін: {s.MinPrice:F2} | сер: {s.AvgPrice:F2} | макс: {s.MaxPrice:F2} грн");
            }
            return true;
        }

        // Пункт 6: Пошук у ціновому діапазоні
        static bool HandlePriceRangeSearch()
        {
            if (!HasOffers()) return true;

            decimal minPrice = ReadDecimal("Мінімальна ціна: ", 0m);
            decimal maxPrice = ReadDecimal("Максимальна ціна: ", 0m);

            if (minPrice > maxPrice)
            {
                Console.WriteLine("Помилка: мінімальна ціна не може перевищувати максимальну.");
                return true;
            }

            var matches = _offers
                .Where(o => o.InStock && o.Price >= minPrice && o.Price <= maxPrice)
                .OrderBy(o => o.Price)
                .ThenBy(o => o.Shop)
                .Select(o => new { o.Product, o.Shop, o.Category, o.Price })
                .ToList();

            Console.WriteLine($"\n--- Наявні пропозиції у діапазоні {minPrice:F2}–{maxPrice:F2} грн ---");

            if (!matches.Any())
            {
                Console.WriteLine("Пропозицій не знайдено.");
                return true;
            }

            foreach (var m in matches)
            {
                Console.WriteLine($"{m.Price:F2} грн — {m.Shop}: {m.Product} ({m.Category})");
            }
            return true;
        }

        // Пункт 7: Список бажань (query-синтаксис з join)
        static bool HandleWishList()
        {
            if (!HasOffers()) return true;

            var matchedWishes = (from w in _wishes
                                 join o in _offers on w.Product equals o.Product
                                 where o.InStock && o.Price <= w.MaxPrice
                                 orderby w.Product, o.Price
                                 select new { w.Product, w.MaxPrice, o.Shop, o.Price })
                                .ToList();

            Console.WriteLine("\n--- Список бажань (підходящі наявні пропозиції) ---");
            if (!matchedWishes.Any())
            {
                Console.WriteLine("Немає пропозицій, що вкладаються у бажаний бюджет.");
                return true;
            }

            foreach (var item in matchedWishes)
            {
                Console.WriteLine($"{item.Product}: {item.Price:F2} грн у «{item.Shop}» (ліміт: {item.MaxPrice:F2} грн)");
            }
            return true;
        }

        // Пункт 8: Асинхронне збереження звіту у JSON
        static async Task<bool> HandleSaveReportAsync()
        {
            if (!HasOffers()) return true;

            var report = BuildCheapestReport();
            string json = JsonSerializer.Serialize(report, _jsonOptions);

            try
            {
                await File.WriteAllTextAsync("price-report.json", json);
                Console.WriteLine("Звіт збережено у файл price-report.json.");
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Не вдалося зберегти звіт: {ex.Message}");
            }

            return true;
        }

        // =========================================================
        // ДОПОМІЖНІ МЕТОДИ
        // =========================================================
        private record CheapestReportItem(
            string Product,
            string Category,
            bool InStock,
            string? Shop,
            decimal? Price,
            string Status);

        static List<CheapestReportItem> BuildCheapestReport()
        {
            return _offers
                .GroupBy(o => o.Product)
                .Select(g =>
                {
                    string category = g.First().Category;
                    var available = g.Where(o => o.InStock).ToList();

                    if (!available.Any())
                    {
                        return new CheapestReportItem(g.Key, category, false, null, null, "немає в наявності");
                    }

                    Offer cheapest = available.MinBy(o => o.Price)!;
                    return new CheapestReportItem(g.Key, category, true, cheapest.Shop, cheapest.Price, "в наявності");
                })
                .OrderBy(r => r.Product)
                .ToList();
        }

        static bool HasOffers()
        {
            if (_offers.Count > 0) return true;
            Console.WriteLine("Немає даних. Спочатку завантажте пропозиції (пункт 2 або 3).");
            return false;
        }

        static decimal ReadDecimal(string prompt, decimal min = decimal.MinValue)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim().Replace(',', '.');
                if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value)
                    && value >= min)
                {
                    return value;
                }
                Console.WriteLine($"Некоректне число. Введіть значення >= {min}.");
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (int.TryParse(input, out int value) && value >= min && value <= max)
                    return value;
                Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
            }
        }
    }
}
