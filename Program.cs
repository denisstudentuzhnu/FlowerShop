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
                        Console.WriteLine("Поки не зроблено.");
                        Pause();
                        break;
                    case "3":
                        Console.WriteLine("Поки не зроблено.");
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
    }
}
