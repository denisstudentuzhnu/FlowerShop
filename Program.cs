using System;
using System.Text;

namespace FlowerShop
{
    internal class Program
    {
        // Довідники лежать у масивах фіксованої довжини, спільних для методів таблиці завозу
        static readonly string[] Kinds = { "Троянди", "Тюльпани", "Хризантеми", "Орхідеї",
                                           "Лілії", "Гербери", "Півонії", "Фікуси" };
        static readonly string[] WeekDays = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

        const double BasePrice = 120.0;   // початкова ціна рослини, грн
        const double DayDiscount = 0.04;  // знижка за кожен день зберігання (4 %)
        const double StaleDays = 7.0;     // після скількох днів товар вважається залежалим
        const double MaxDays = 25.0;      // за 25 днів знижка сягає 100 %, далі ціна була б від'ємною

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            bool running = true;

            while (running)
            {
                ShowMenu();
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowAbout(); Pause(); break;
                    case "2": ShowDiscountTable(); Pause(); break;
                    case "3": ShowDeliveryTable(); Pause(); break;
                    case "0": running = false; Console.WriteLine("До побачення."); break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }
        }

        // ---------- Меню та службові методи ----------

        static void ShowMenu()
        {
            Console.WriteLine("=== Квітковий магазин ===");
            Console.WriteLine("1 — довідка про застосунок");
            Console.WriteLine("2 — таблиця ціни зі знижкою за залежалість");
            Console.WriteLine("3 — завіз квітів за тиждень");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Пауза після дії, щоб результат не зник разом із очищенням екрана
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Пункт 1: довідка про тему, сутності й поля
        static void ShowAbout()
        {
            Console.WriteLine("Тема: облік товару в квітковому магазині.");
            Console.WriteLine("Сутності: Користувач, Позиція, Вид (довідник).");
            Console.WriteLine("Головна сутність: Позиція. Поля запису (8):");
            Console.WriteLine("  1. Код                — int (призначає програма)");
            Console.WriteLine("  2. Назва рослини      — string");
            Console.WriteLine("  3. Код виду           — int (посилання на довідник «Вид»)");
            Console.WriteLine("  4. Висота             — string");
            Console.WriteLine("  5. Ціна               — double");
            Console.WriteLine("  6. Кількість          — int");
            Console.WriteLine("  7. Дата завозу        — DateTime");
            Console.WriteLine("  8. Потребує поливу    — bool");
            Console.WriteLine("Підсумкова величина: товар, що залежався понад 7 днів.");
        }

        // ---------- Обчислення (нічого не виводять і не читають) ----------

        // Ціна рослини після заданої кількості днів зберігання
        static double CalculatePrice(double basePrice, double dayDiscount, double days)
        {
            return basePrice * (1 - dayDiscount * days);
        }

        // Знижка у відсотках після заданої кількості днів зберігання
        static double CalculateDiscountPercent(double dayDiscount, double days)
        {
            return dayDiscount * days * 100;
        }

        // Чи вважається товар залежалим (пролежав понад StaleDays днів)
        static bool IsStale(double days)
        {
            return days > StaleDays;
        }

        // Завіз одного виду в один день тижня (стебел): детермінована формула 20-65
        static int GetDeliveryQty(int row, int col)
        {
            return 20 + (row * 7 + col * 11) % 10 * 5;
        }

        // ---------- Пункт 2: таблиця ціни зі знижкою ----------

        // Поки що межі й крок задані константами; введення з перевіркою додам окремим кроком
        static void ShowDiscountTable()
        {
            PrintDiscountTable(0.0, 8.0, 0.5);
        }

        // Табулювання: ціна залежно від кількості днів від from до to з кроком step
        static void PrintDiscountTable(double from, double to, double step)
        {
            Console.WriteLine("Ціна рослини залежно від тривалості зберігання");
            Console.WriteLine($"{"Днів",8}{"Знижка, %",12}{"Ціна, грн",14}{"Примітка",14}");
            Console.WriteLine(new string('-', 48));

            // 1e-9 — запас, щоб остання стрічка не зникла через похибку дробових чисел
            for (double days = from; days <= to + 1e-9; days += step)
            {
                double discount = CalculateDiscountPercent(DayDiscount, days);
                double price = CalculatePrice(BasePrice, DayDiscount, days);
                string note = IsStale(days) ? "залежався" : "";

                Console.WriteLine($"{days,8:F1}{discount,12:F1}{price,14:F2}{note,14}");
            }
        }

        // ---------- Пункт 3: таблиця завозу ----------

        // Питає розміри таблиці; -1 означає помилку вводу
        static void ShowDeliveryTable()
        {
            int rows = ReadInRange($"Кількість видів (1-{Kinds.Length}): ", Kinds.Length);
            if (rows < 0)
            {
                Console.WriteLine($"Помилка: потрібне ціле число від 1 до {Kinds.Length}. Таблицю не побудовано.");
                return;
            }

            int cols = ReadInRange($"Кількість днів (1-{WeekDays.Length}): ", WeekDays.Length);
            if (cols < 0)
            {
                Console.WriteLine($"Помилка: потрібне ціле число від 1 до {WeekDays.Length}. Таблицю не побудовано.");
                return;
            }

            Console.WriteLine();
            PrintDeliveryTable(rows, cols);
        }

        // Таблиця «види × дні тижня» з підсумками по рядках, стовпцях і загальним
        static void PrintDeliveryTable(int rows, int cols)
        {
            int[] colSums = new int[cols];
            int grandTotal = 0;
            int lineWidth = 14 + 8 * (cols + 1);

            Console.WriteLine("Завіз квітів за тиждень (стебел на день)");

            Console.Write($"{"Вид",-14}");
            for (int col = 0; col < cols; col++)
            {
                Console.Write($"{WeekDays[col],8}");
            }
            Console.WriteLine($"{"Разом",8}");
            Console.WriteLine(new string('-', lineWidth));

            for (int row = 0; row < rows; row++)
            {
                int rowSum = 0; // свіжий лічильник для кожного рядка
                Console.Write($"{Kinds[row],-14}");

                for (int col = 0; col < cols; col++)
                {
                    int qty = GetDeliveryQty(row, col);
                    rowSum += qty;
                    colSums[col] += qty;
                    Console.Write($"{qty,8}");
                }

                grandTotal += rowSum;
                Console.WriteLine($"{rowSum,8}");
            }

            Console.WriteLine(new string('-', lineWidth));
            Console.Write($"{"Разом",-14}");
            for (int col = 0; col < cols; col++)
            {
                Console.Write($"{colSums[col],8}");
            }
            Console.WriteLine($"{grandTotal,8}");
        }

        // Читає ціле число від 1 до max; при будь-якій помилці повертає -1
        static int ReadInRange(string prompt, int max)
        {
            Console.Write(prompt);
            string text = Console.ReadLine();

            if (int.TryParse(text, out int value) && value >= 1 && value <= max)
            {
                return value;
            }
            return -1;
        }
    }
}
