using System;
using System.Text;

namespace FlowerShop
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // Щоб кирилиця коректно виводилась у консолі
            Console.OutputEncoding = Encoding.UTF8;

            // Єдиний спосіб вийти з меню — змінна running
            bool running = true;

            while (running)
            {
                Console.WriteLine("=== Квітковий магазин ===");
                Console.WriteLine("1 — довідка про застосунок");
                Console.WriteLine("2 — таблиця ціни зі знижкою за залежалість");
                Console.WriteLine("3 — завіз квітів за тиждень");
                Console.WriteLine("0 — вихід");
                Console.Write("Ваш вибір: ");

                // Читаємо рядок, а не число: Enter або літера не призведуть до падіння
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ShowAbout();
                        Pause();
                        break;
                    case "2":
                        ShowDiscountTable();
                        Pause();
                        break;
                    case "3":
                        ShowDeliveryTable();
                        Pause();
                        break;
                    case "0":
                        running = false;
                        Console.WriteLine("До побачення.");
                        break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }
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

        // Пункт 2: табулювання ціни залежно від кількості днів, які товар пролежав
        static void ShowDiscountTable()
        {
            const double basePrice = 120.0;   // початкова ціна рослини, грн
            const double dayDiscount = 0.04;  // знижка за кожен день зберігання (4 %)

            double from = 0.0;   // початок проміжку, днів
            double to = 8.0;     // кінець проміжку, днів
            double step = 0.5;   // дробовий крок

            Console.WriteLine("Ціна рослини залежно від тривалості зберігання");
            Console.WriteLine($"{"Днів",8}{"Знижка, %",12}{"Ціна, грн",14}{"Примітка",14}");
            Console.WriteLine(new string('-', 48));

            // 1e-9 — запас, щоб остання стрічка не зникла через похибку дробових чисел
            for (double days = from; days <= to + 1e-9; days += step)
            {
                double discount = dayDiscount * days * 100;        // знижка у відсотках
                double price = basePrice * (1 - dayDiscount * days); // ціна зі знижкою
                string note = days > 7 ? "залежався" : "";         // позначка для товару понад 7 днів

                Console.WriteLine($"{days,8:F1}{discount,12:F1}{price,14:F2}{note,14}");
            }
        }

        // Пункт 3: таблиця з двома входами (види × дні тижня) з підсумками
        static void ShowDeliveryTable()
        {
            string[] kinds = { "Троянди", "Тюльпани", "Хризантеми", "Орхідеї",
                               "Лілії", "Гербери", "Півонії", "Фікуси" };
            string[] days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

            // Розміри таблиці питаємо в користувача; -1 означає помилку вводу
            int rows = ReadInRange($"Кількість видів (1-{kinds.Length}): ", kinds.Length);
            if (rows < 0)
            {
                Console.WriteLine($"Помилка: потрібне ціле число від 1 до {kinds.Length}. Таблицю не побудовано.");
                return;
            }

            int cols = ReadInRange($"Кількість днів (1-{days.Length}): ", days.Length);
            if (cols < 0)
            {
                Console.WriteLine($"Помилка: потрібне ціле число від 1 до {days.Length}. Таблицю не побудовано.");
                return;
            }

            int[] colSums = new int[cols]; // підсумки по стовпцях
            int grandTotal = 0;            // загальний підсумок
            int lineWidth = 14 + 8 * (cols + 1);

            Console.WriteLine();
            Console.WriteLine("Завіз квітів за тиждень (стебел на день)");

            // Шапка друкується до зовнішнього циклу
            Console.Write($"{"Вид",-14}");
            for (int col = 0; col < cols; col++)
            {
                Console.Write($"{days[col],8}");
            }
            Console.WriteLine($"{"Разом",8}");
            Console.WriteLine(new string('-', lineWidth));

            // Зовнішній цикл — рядки, внутрішній — стовпці
            for (int row = 0; row < rows; row++)
            {
                int rowSum = 0; // лічильник підсумку рядка: свіжий для кожного рядка
                Console.Write($"{kinds[row],-14}");

                for (int col = 0; col < cols; col++)
                {
                    int qty = 20 + (row * 7 + col * 11) % 10 * 5; // 20-65 стебел
                    rowSum += qty;
                    colSums[col] += qty;
                    Console.Write($"{qty,8}");
                }

                grandTotal += rowSum;
                Console.WriteLine($"{rowSum,8}"); // новий рядок — після внутрішнього циклу
            }

            // Рядок підсумків по стовпцях і загальний підсумок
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
