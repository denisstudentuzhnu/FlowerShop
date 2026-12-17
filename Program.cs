using System;
using System.Globalization;
using System.Text;

namespace FlowerShop
{
    internal class Program
    {
        const double BasePrice = 120.0;   // початкова ціна рослини, грн
        const double DayDiscount = 0.04;  // знижка за кожен день зберігання (4 %)
        const double StaleDays = 7.0;     // після скількох днів товар вважається залежалим
        const double MaxDays = 25.0;      // за 25 днів знижка сягає 100 %, далі ціна була б від'ємною
        const int Capacity = 100;         // місткість масиву цін
        const double MaxPrice = 10000.0;  // верхня межа ціни одного запису, грн

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Довідники — локальні масиви Main; методи отримують їх параметрами
            string[] kinds = { "Троянди", "Тюльпани", "Хризантеми", "Орхідеї",
                               "Лілії", "Гербери", "Півонії", "Фікуси" };
            string[] weekDays = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

            // Єдиний масив цін і лічильник заповнених місць живуть у Main;
            // методи отримують їх лише параметрами
            double[] prices = new double[Capacity];
            int count = 0;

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
                    case "3": ShowDeliveryTable(kinds, weekDays); Pause(); break;
                    case "4":
                        double newPrice = ReadDouble($"Ціна рослини, грн (0-{MaxPrice}): ", 0, MaxPrice);
                        AddValue(prices, ref count, newPrice, Capacity);
                        Console.WriteLine($"Позицій у списку: {count}.");
                        Pause();
                        break;
                    case "5": PrintValues(prices, count); Pause(); break;
                    case "6": ShowStatistics(prices, count); Pause(); break;
                    case "7":
                        int number = ReadInt("Номер позиції для видалення: ", int.MinValue, int.MaxValue);
                        RemoveAt(prices, ref count, number);
                        Console.WriteLine($"Позицій у списку: {count}.");
                        Pause();
                        break;
                    case "8": ShowPassingDemo(); Pause(); break;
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
            Console.WriteLine("4 — додати ціну до списку");
            Console.WriteLine("5 — показати список цін");
            Console.WriteLine("6 — показати статистику");
            Console.WriteLine("7 — видалити позицію за номером");
            Console.WriteLine("8 — дослід: значиме й посилальне передавання");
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

        // Питає межі й крок у користувача та будує таблицю
        static void ShowDiscountTable()
        {
            double from = ReadDouble($"Початок проміжку, днів (0-{MaxDays}): ", 0, MaxDays);
            double to = ReadDouble($"Кінець проміжку, днів ({from}-{MaxDays}): ", from, MaxDays);
            double step = ReadDouble("Крок, днів (0,1-25): ", 0.1, MaxDays);

            Console.WriteLine();
            PrintDiscountTable(from, to, step);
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

        // Питає розміри таблиці та будує її
        static void ShowDeliveryTable(string[] kinds, string[] weekDays)
        {
            int rows = ReadInt($"Кількість видів (1-{kinds.Length}): ", 1, kinds.Length);
            int cols = ReadInt($"Кількість днів (1-{weekDays.Length}): ", 1, weekDays.Length);

            Console.WriteLine();
            PrintDeliveryTable(kinds, weekDays, rows, cols);
        }

        // Таблиця «види × дні тижня» з підсумками по рядках, стовпцях і загальним
        static void PrintDeliveryTable(string[] kinds, string[] weekDays, int rows, int cols)
        {
            int[] colSums = new int[cols];
            int grandTotal = 0;
            int lineWidth = 14 + 8 * (cols + 1);

            Console.WriteLine("Завіз квітів за тиждень (стебел на день)");

            Console.Write($"{"Вид",-14}");
            for (int col = 0; col < cols; col++)
            {
                Console.Write($"{weekDays[col],8}");
            }
            Console.WriteLine($"{"Разом",8}");
            Console.WriteLine(new string('-', lineWidth));

            for (int row = 0; row < rows; row++)
            {
                int rowSum = 0; // свіжий лічильник для кожного рядка
                Console.Write($"{kinds[row],-14}");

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

        // ---------- Робота з масивом цін (масив і лічильник — лише параметри) ----------

        // Додає ціну в кінець масиву. Масив іде без ref (він посилальний),
        // лічильник — з ref, інакше збільшення «забулося» б після виходу з методу
        static void AddValue(double[] values, ref int count, double newValue, int capacity)
        {
            if (count == capacity)
            {
                Console.WriteLine("Місця більше немає.");
                return;
            }

            values[count] = newValue;
            count++;
        }

        // Видаляє елемент із номером index (нумерація з 1, як у таблиці), зсуваючи решту вліво.
        // Неправильний номер — повідомлення й вихід без змін
        static void RemoveAt(double[] values, ref int count, int index)
        {
            if (index < 1 || index > count)
            {
                Console.WriteLine($"Немає позиції з номером {index}. Список не змінено.");
                return;
            }

            double removed = values[index - 1];

            // Кожен наступний елемент стає на місце попереднього
            for (int i = index - 1; i < count - 1; i++)
            {
                values[i] = values[i + 1];
            }

            count--;
            values[count] = 0; // звільнене місце не тримає старе значення

            Console.WriteLine($"Видалено позицію № {index} ({removed:F2} грн).");
        }

        // Виводить перші count елементів таблицею з номерами
        static void PrintValues(double[] values, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Список порожній.");
                return;
            }

            Console.WriteLine("Список цін");
            Console.WriteLine($"{"№",4}{"Ціна, грн",14}");
            Console.WriteLine(new string('-', 18));

            for (int i = 0; i < count; i++)
            {
                Console.WriteLine($"{i + 1,4}{values[i],14:F2}");
            }
        }

        // Повертає два результати: суму та середнє (out-параметри)
        static void Statistics(double[] values, int count, out double sum, out double average)
        {
            sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum += values[i];
            }

            // count > 0: без перевірки порожній набір дав би NaN
            average = count > 0 ? sum / count : 0;
        }

        // Шукає найбільше значення й його номер (з 1). Повертає false для порожнього набору
        static bool FindMax(double[] values, int count, out double max, out int number)
        {
            max = 0;
            number = 0;

            if (count == 0)
            {
                return false;
            }

            max = values[0];
            number = 1;
            for (int i = 1; i < count; i++)
            {
                if (values[i] > max)
                {
                    max = values[i];
                    number = i + 1;
                }
            }

            return true;
        }

        // Збирає результати Statistics і FindMax та виводить їх; сама нічого не читає
        static void ShowStatistics(double[] values, int count)
        {
            if (!FindMax(values, count, out double max, out int number))
            {
                Console.WriteLine("Список порожній — статистики немає.");
                return;
            }

            Statistics(values, count, out double sum, out double average);

            Console.WriteLine($"Позицій:          {count}");
            Console.WriteLine($"Сума цін:         {sum:F2} грн");
            Console.WriteLine($"Середня ціна:     {average:F2} грн");
            Console.WriteLine($"Найдорожча:       {max:F2} грн (№ {number})");
        }

        // ---------- Дослід: значиме проти посилального ----------

        // Намагається змінити int-параметр: змінюється лише копія
        static void TryChangeInt(int value)
        {
            value = value + 100;
            Console.WriteLine($"  всередині TryChangeInt: value = {value}");
        }

        // Змінює елемент масиву: масив один і той самий, тому зміна видна ззовні
        static void ChangeElement(double[] values)
        {
            values[0] = values[0] + 100;
            Console.WriteLine($"  всередині ChangeElement: values[0] = {values[0]}");
        }

        // Пастка: підміна масиву цілком змінює лише копію посилання
        static void ReplaceArray(double[] values)
        {
            values = new double[] { 1, 2, 3 };
            Console.WriteLine($"  всередині ReplaceArray: values[0] = {values[0]}");
        }

        // Виводить стан до й після кожного виклику
        static void ShowPassingDemo()
        {
            int price = 50;
            double[] prices = { 50, 70, 90 };

            Console.WriteLine("1. Значиме (int) без ref");
            Console.WriteLine($"  до:    price = {price}");
            TryChangeInt(price);
            Console.WriteLine($"  після: price = {price}");

            Console.WriteLine("2. Посилальне (масив): зміна елемента");
            Console.WriteLine($"  до:    prices[0] = {prices[0]}");
            ChangeElement(prices);
            Console.WriteLine($"  після: prices[0] = {prices[0]}");

            Console.WriteLine("3. Посилальне (масив): підміна цілком");
            Console.WriteLine($"  до:    prices[0] = {prices[0]}");
            ReplaceArray(prices);
            Console.WriteLine($"  після: prices[0] = {prices[0]}");
        }

        // ---------- Введення з перевіркою ----------

        // Читає дробове число з межами [min, max]; питає знову, доки не отримає прийнятне.
        // Приймає і кому, і крапку як роздільник.
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                // InvariantCulture: розбір не залежить від налаштувань ОС
                if (text == null ||
                    !double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float,
                                     CultureInfo.InvariantCulture, out double value))
                {
                    Console.WriteLine("Помилка: потрібне число (наприклад, 2,5).");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Читає ціле число з межами [min, max]; питає знову, доки не отримає прийнятне
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: потрібне ціле число.");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }
    }
}
