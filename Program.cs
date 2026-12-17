using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace FlowerShop
{
    internal class Program
    {
        const double BasePrice = 120.0;   // початкова ціна рослини, грн
        const double DayDiscount = 0.04;  // знижка за кожен день зберігання (4 %)
        const double StaleDays = 7.0;     // після скількох днів товар вважається залежалим
        const double MaxDays = 25.0;      // за 25 днів знижка сягає 100 %, далі ціна була б від'ємною
        const int Capacity = 100;         // місткість сховища (однакова для всіх масивів)
        const int MaxName = 50;           // довжина назви рослини (у таблиці обрізається через Fit)
        const int CatCapacity = 20;       // місткість довідника видів
        const int MaxQuantity = 10000;    // верхня межа кількості, шт
        const double MaxPrice = 10000.0;  // верхня межа ціни одного запису, грн
        const int UserCapacity = 20;      // місткість масивів користувачів
        const string RoleUser = "користувач";
        const string RoleAdmin = "адміністратор";


        // ---------- Сховище: паралельні масиви (один запис = один індекс) ----------
        static int[] ids = new int[Capacity];                 // код (призначає програма)
        static string[] names = new string[Capacity];         // назва рослини
        static int[] kindIds = new int[Capacity];             // код виду (посилання на довідник)
        static string[] heights = new string[Capacity];       // висота
        static double[] prices = new double[Capacity];        // ціна, грн
        static int[] quantities = new int[Capacity];          // кількість, шт
        static DateTime[] deliveryDates = new DateTime[Capacity]; // дата завозу
        static bool[] needsWater = new bool[Capacity];        // потребує поливу
        static int count = 0;    // скільки комірок зайнято
        static int nextId = 1;   // наступний код; окремо від count

        // ---------- Довідник видів: паралельні масиви ----------
        static int[] catIds = new int[CatCapacity];           // код виду
        static string[] catNames = new string[CatCapacity];   // назва виду (унікальна)
        static bool[] catActive = new bool[CatCapacity];      // чи пропонується при додаванні запису
        static int catCount = 0;
        static int nextCatId = 1;

        // ---------- Користувачі: паралельні масиви ----------
        static int[] userIds = new int[UserCapacity];            // код користувача
        static string[] logins = new string[UserCapacity];       // логін (унікальний без урахування регістру)
        static int[] hashes = new int[UserCapacity];             // відбиток пароля; сам пароль не зберігається
        static string[] fullNames = new string[UserCapacity];    // прізвище та ім'я
        static string[] roles = new string[UserCapacity];        // роль: користувач / адміністратор
        static bool[] userActive = new bool[UserCapacity];       // чи може входити
        static int userCount = 0;
        static int nextUserId = 1;
        static int currentUser = -1;                             // індекс того, хто увійшов; -1 — ніхто

        static bool dirty = false;   // є незбережені зміни (ставлять методи, що правлять дані; скидає збереження/завантаження)

        static readonly string[] MonthNames = { "Січ", "Лют", "Бер", "Кві", "Тра", "Чер",
                                                "Лип", "Сер", "Вер", "Жов", "Лис", "Гру" };

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            ShowFilePaths();
            LoadAll();        // довідник, користувачі, потім записи
            EnsureAdmin();
            dirty = false;    // автостворений адмін не вважається зміною

            string[] kinds = { "Троянди", "Тюльпани", "Хризантеми", "Орхідеї",
                               "Лілії", "Гербери", "Півонії", "Фікуси" };
            string[] weekDays = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

            // Поки ніхто не увійшов, доступний лише екран входу
            while (AuthScreen())
            {
                RunMenu(kinds, weekDays);
                currentUser = -1;   // вийшов з облікового запису — знову екран входу
            }
            AskSaveOnExit();
            Console.WriteLine("До побачення.");
        }

        // Екран входу; false — вихід із програми, true — хтось увійшов
        static bool AuthScreen()
        {
            while (true)
            {
                Console.WriteLine("=== Вхід у застосунок ===");
                Console.WriteLine("1 — увійти");
                Console.WriteLine("2 — зареєструватися");
                Console.WriteLine("0 — вихід");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine();
                Console.WriteLine();

                if (choice == "1")
                {
                    int user = Login();
                    if (user >= 0)
                    {
                        currentUser = user;
                        Console.WriteLine($"Вітаємо, {fullNames[user]} ({roles[user]}).");
                        Pause();
                        return true;
                    }
                }
                else if (choice == "2") Register();
                else if (choice == "0") return false;
                else Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                Pause();
            }
        }

        // Вхід: індекс користувача або -1. Одне повідомлення на обидві помилки,
        // щоб сторонній не міг з'ясувати, які логіни існують
        static int Login()
        {
            string login = ReadText("Логін: ", 1, 20);
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower() && hashes[i] == hash && userActive[i])
                {
                    return i;
                }
            }
            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // Головне меню сеансу; повертається, коли користувач вибирає «вийти»
        static void RunMenu(string[] kinds, string[] weekDays)
        {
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
                    case "4": PrintItems(); Pause(); break;
                    case "5": AddItem(); Pause(); break;
                    case "6": FillSample(); Pause(); break;
                    case "7": SearchByName(); Pause(); break;
                    case "8": SearchByPrice(); Pause(); break;
                    case "9": EditItem(); Pause(); break;
                    case "10": DeleteItem(); Pause(); break;
                    case "11": ShowSummary(); Pause(); break;
                    case "12": PrintCategories(); Pause(); break;
                    case "13": AddCategory(); Pause(); break;
                    case "14": ToggleCategory(); Pause(); break;
                    case "15": ShowPivot(); Pause(); break;
                    case "16": CharExperiment(); Pause(); break;
                    case "17": ChangePassword(); Pause(); break;
                    case "18": if (RequireAdmin()) SaveAll(); Pause(); break;
                    case "20": if (RequireAdmin()) CsvMenu(); Pause(); break;
                    case "19":
                        if (!LoadFromMenu()) running = false;   // обліковий запис зник після завантаження
                        Pause();
                        break;
                    case "0": running = false; Console.WriteLine("Ви вийшли з облікового запису."); break;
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
            bool admin = roles[currentUser] == RoleAdmin;
            Console.WriteLine($"=== Квітковий магазин === {logins[currentUser]} ({roles[currentUser]})");
            Console.WriteLine("1 — довідка про застосунок");
            Console.WriteLine("2 — таблиця ціни зі знижкою за залежалість");
            Console.WriteLine("3 — завіз квітів за тиждень");
            Console.WriteLine("4 — показати всі позиції");
            if (admin) Console.WriteLine("5 — додати позицію");
            if (admin) Console.WriteLine("6 — заповнити тестовими даними");
            Console.WriteLine("7 — пошук за частиною тексту (усі поля)");
            Console.WriteLine("8 — пошук за діапазоном ціни");
            if (admin) Console.WriteLine("9 — змінити позицію");
            if (admin) Console.WriteLine("10 — видалити позицію");
            Console.WriteLine("11 — підсумки");
            Console.WriteLine("12 — довідник видів");
            if (admin) Console.WriteLine("13 — додати вид у довідник");
            if (admin) Console.WriteLine("14 — вимкнути / увімкнути вид");
            Console.WriteLine("15 — зведена таблиця (види × місяці)");
            Console.WriteLine("16 — дослід із кодами символів");
            Console.WriteLine("17 — змінити пароль");
            if (admin) Console.WriteLine("18 — зберегти дані у файли");
            if (admin) Console.WriteLine("19 — завантажити дані з файлів");
            if (admin) Console.WriteLine("20 — експорт / імпорт CSV");
            Console.WriteLine("0 — вийти з облікового запису");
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


        // ---------- Сховище позицій ----------

        // Єдине місце, де значення потрапляють у масиви: усі вісім комірок
        // з одним індексом count заповнюються разом, тому записи не розсинхронізуються.
        // Місткість перевіряє той, хто викликає, до введення даних.
        static void AddRecord(string name, int kindId, string height, double price,
                              int quantity, DateTime deliveryDate, bool water)
        {
            ids[count] = nextId;
            names[count] = name;
            kindIds[count] = kindId;
            heights[count] = height;
            prices[count] = price;
            quantities[count] = quantity;
            deliveryDates[count] = deliveryDate;
            needsWater[count] = water;
            count++;   // лише після всіх присвоєнь
            nextId++;
            dirty = true;
        }

        // Пункт 5: збирає всі поля у локальні змінні й лише потім пише в масиви
        static void AddItem()
        {
            if (!RequireAdmin()) return;   // захист у самому методі, а не лише в меню

            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене.");
                return;
            }

            if (CountActiveCategories() == 0)
            {
                Console.WriteLine("Немає активних видів. Спершу додайте вид (пункт 13).");
                return;
            }

            string name = ReadName($"Назва рослини (до {MaxName} символів): ", MaxName);
            int kindId = PickCategory(-1);
            string height = ReadText("Висота (наприклад, 40-50 см): ", 12);
            double price = ReadDouble($"Ціна, грн (0,01-{MaxPrice}): ", 0.01, MaxPrice);
            int quantity = ReadInt($"Кількість, шт (1-{MaxQuantity}): ", 1, MaxQuantity);
            DateTime date = ReadDate("Дата завозу (дд.мм.рррр): ");
            bool water = ReadBool("Потребує поливу (так/ні): ");

            AddRecord(name, kindId, height, price, quantity, date, water);
            Console.WriteLine($"Додано позицію №{ids[count - 1]}.");
        }

        // Пункт 4: таблиця всіх позицій; перебір до count, а не до Length
        static void PrintItems()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            PrintHeader();

            for (int i = 0; i < count; i++)
            {
                PrintRow(i);
            }

            Console.WriteLine($"\nЗаписів: {count}.");
            Console.WriteLine($"Залежалих (понад {StaleDays} днів): {CountStale(deliveryDates, count, DateTime.Today)}");
        }

        // Підсумкова величина: скільки позицій залежалося (IsStale). Нічого не виводить;
        // порожнє сховище дає 0 — ділення тут немає
        static int CountStale(DateTime[] dates, int itemCount, DateTime today)
        {
            int result = 0;
            for (int i = 0; i < itemCount; i++)
            {
                if (IsStale((today - dates[i]).TotalDays))
                {
                    result++;
                }
            }
            return result;
        }

        // Пункт 6: готові записи без запитань; дати рахуються від сьогодні
        static void FillSample()
        {
            if (!RequireAdmin()) return;   // захист у самому методі, а не лише в меню

            if (count + 6 > Capacity)
            {
                Console.WriteLine("Недостатньо місця для тестових даних.");
                return;
            }

            DateTime today = DateTime.Today;
            if (!EnsureDefaultCategories()) return;
            AddRecord("Троянди червоні", KindId("Троянди"), "50-60 см", 85.5, 40, today.AddDays(-2), false);
            AddRecord("Тюльпани жовті", KindId("Тюльпани"), "30-40 см", 32.0, 120, today.AddDays(-9), false);
            AddRecord("Орхідея фаленопсис", KindId("Орхідеї"), "40-50 см", 450.0, 8, today.AddDays(-5), true);
            AddRecord("Хризантема біла", KindId("Хризантеми"), "60-70 см", 64.9, 60, today.AddDays(-12), false);
            AddRecord("Фікус Бенджаміна", KindId("Фікуси"), "100-120 см", 380.0, 5, today.AddDays(-1), true);
            AddRecord("Півонії рожеві", KindId("Півонії"), "40-50 см", 99.0, 35, today.AddDays(-8), false);
            Console.WriteLine($"Додано 6 тестових позицій. Усього: {count}.");
        }
        // ---------- Лабораторна 11: пошук ----------

        // Лінійний пошук: індекс запису з таким кодом або -1, якщо його немає
        static int FindIndexById(int[] idArray, int itemCount, int id)
        {
            for (int i = 0; i < itemCount; i++)
            {
                if (idArray[i] == id) return i;   // знайшли — виходимо одразу
            }
            return -1;
        }

        // Шапка таблиці позицій
        static void PrintHeader()
        {
            Console.WriteLine($"{"№",4}{"Назва",-23}{"Вид",-13}{"Висота",-12}{"Ціна, грн",10}{"К-сть",7}{"Дата завозу",13}{"Полив",8}");
            Console.WriteLine(new string('-', 90));
        }

        // Лабораторна 13: рівно width символів. Задовге значення обрізається з «…»,
        // закоротке доповнюється пробілами (ширина у форматуванні — лише мінімум).
        static string Fit(string value, int width)
        {
            if (value.Length <= width) return value.PadRight(width);   // Substring на короткому рядку кинув би виняток
            return value.Substring(0, width - 1) + "…";                // «…» займає одну позицію
        }

        // Один рядок таблиці: запис з індексом i
        static void PrintRow(int i)
        {
            string water = needsWater[i] ? "так" : "ні";
            Console.WriteLine($"{ids[i],4}{Fit(names[i], 22)} {Fit(CategoryName(kindIds[i]), 12)} {Fit(heights[i], 12)}{prices[i],10:F2}{quantities[i],7}{deliveryDates[i],13:dd.MM.yyyy}{water,8}");
        }

        // Лабораторна 13: збіг без урахування регістру; fromStart — лише з початку значення
        static bool TextMatches(string value, string query, bool fromStart)
        {
            if (fromStart) return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
            return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Пункт 7: один запит шукається в усіх текстових полях (назва, вид, висота);
        // запит нормалізується так само, як збережені значення; поруч із записом — поле збігу
        static void SearchByName()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            Console.Write("Частина тексту (назва, вид, висота): ");
            string query = Normalize(Console.ReadLine());
            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати.");
                return;
            }
            int mode = ReadInt("Режим: 1 — будь-де у значенні, 2 — з початку значення: ", 1, 2);
            bool fromStart = mode == 2;
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                string fields = "";
                if (TextMatches(names[i], query, fromStart)) fields = "назва";
                if (TextMatches(CategoryName(kindIds[i]), query, fromStart))
                    fields += (fields.Length > 0 ? ", " : "") + "вид";
                if (TextMatches(heights[i], query, fromStart))
                    fields += (fields.Length > 0 ? ", " : "") + "висота";

                if (fields.Length > 0)
                {
                    if (found == 0) PrintHeader();   // шапка лише коли є що показувати
                    PrintRow(i);
                    Console.WriteLine($"{"",4}  збіг у полі: {fields}");
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            else
                Console.WriteLine($"\nЗнайдено: {found}.");
        }

        // Пункт 8: пошук за діапазоном ціни; верхня межа не може бути меншою за нижню
        static void SearchByPrice()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            double from = ReadDouble($"Ціна від, грн (0-{MaxPrice}): ", 0, MaxPrice);
            double to = ReadDouble($"Ціна до, грн ({from}-{MaxPrice}): ", from, MaxPrice);
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                if (prices[i] >= from && prices[i] <= to)
                {
                    if (found == 0) PrintHeader();
                    PrintRow(i);
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"У діапазоні {from}-{to} грн позицій немає.");
            else
                Console.WriteLine($"\nЗнайдено: {found}.");
        }

        // ---------- Лабораторна 11: зміна й видалення ----------

        // Пункт 9: зміна запису за кодом; порожній Enter лишає поле як було, код не змінюється
        static void EditItem()
        {
            if (!RequireAdmin()) return;   // захист у самому методі, а не лише в меню

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер позиції: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Позиції №{id} немає.");
                return;
            }

            Console.WriteLine("Порожній Enter лишає поле без змін.");
            names[index] = EditName($"Назва [{names[index]}]: ", names[index], MaxName);
            kindIds[index] = PickCategory(kindIds[index]);
            heights[index] = EditText($"Висота [{heights[index]}]: ", heights[index], 12);
            prices[index] = EditDouble($"Ціна [{prices[index]:F2}] (0,01-{MaxPrice}): ", prices[index], 0.01, MaxPrice);
            quantities[index] = EditInt($"Кількість [{quantities[index]}] (1-{MaxQuantity}): ", quantities[index], 1, MaxQuantity);
            deliveryDates[index] = EditDate($"Дата завозу [{deliveryDates[index]:dd.MM.yyyy}]: ", deliveryDates[index]);
            needsWater[index] = EditBool($"Потребує поливу [{(needsWater[index] ? "так" : "ні")}] (так/ні): ", needsWater[index]);

            dirty = true;
            Console.WriteLine($"Позицію №{id} змінено.");
        }

        // Пункт 10: видалення за кодом зі зсувом усіх масивів уліво
        static void DeleteItem()
        {
            if (!RequireAdmin()) return;   // захист у самому методі, а не лише в меню

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер позиції: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Позиції №{id} немає.");
                return;
            }

            Console.Write($"Видалити позицію №{id} ({names[index]})? (так/ні): ");
            if ((Console.ReadLine() ?? "").Trim().ToLower() != "так")
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // до count - 1: на останньому витку береться i + 1
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                names[i] = names[i + 1];
                kindIds[i] = kindIds[i + 1];
                heights[i] = heights[i + 1];
                prices[i] = prices[i + 1];
                quantities[i] = quantities[i + 1];
                deliveryDates[i] = deliveryDates[i + 1];
                needsWater[i] = needsWater[i + 1];
            }
            count--;   // остання комірка тепер поза count; наступне додавання її перезапише

            dirty = true;
            Console.WriteLine($"Позицію №{id} видалено. Лишилося записів: {count}.");
        }

        // ---------- Редагування: порожній ввід = лишити поточне значення ----------

        static string EditText(string prompt, string current, int maxLen)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0) return current;
                if (text.Length <= maxLen) return text;
                Console.WriteLine($"Помилка: не більше {maxLen} символів.");
            }
        }

        static int EditInt(string prompt, int current, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0) return current;
                if (!int.TryParse(text, out int value))
                    Console.WriteLine("Помилка: потрібне ціле число.");
                else if (value < min || value > max)
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                else
                    return value;
            }
        }

        static double EditDouble(string prompt, double current, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0) return current;
                if (!double.TryParse(text.Replace(',', '.'), NumberStyles.Float,
                                     CultureInfo.InvariantCulture, out double value))
                    Console.WriteLine("Помилка: потрібне число (наприклад, 2,5).");
                else if (value < min || value > max)
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                else
                    return value;
            }
        }

        static DateTime EditDate(string prompt, DateTime current)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0) return current;
                if (DateTime.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture,
                                           DateTimeStyles.None, out DateTime value) &&
                    value <= DateTime.Today)
                    return value;
                Console.WriteLine("Помилка: дата у форматі дд.мм.рррр, не пізніше за сьогоднішню.");
            }
        }

        static bool EditBool(string prompt, bool current)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text.Length == 0) return current;
                if (text == "так") return true;
                if (text == "ні") return false;
                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }

        // ---------- Лабораторна 11: підсумки ----------

        // Усі підсумки за ОДИН прохід. Нічого не виводить; результати — через out.
        // Для порожнього сховища (n == 0) віддає нулі й не торкається priceArray[0].
        static void CalcSummary(double[] priceArray, int[] idArray, DateTime[] dates, int n, DateTime today,
                                out int total, out int stale,
                                out double maxPrice, out int maxId,
                                out double minPrice, out int minId,
                                out double avgPrice)
        {
            total = n;
            stale = 0;
            maxPrice = 0; maxId = 0;
            minPrice = 0; minId = 0;
            avgPrice = 0;
            if (n == 0) return;

            double sum = 0;
            maxPrice = priceArray[0]; maxId = idArray[0];   // старт з першого елемента, а не з нуля
            minPrice = priceArray[0]; minId = idArray[0];

            for (int i = 0; i < n; i++)
            {
                sum += priceArray[i];
                if (priceArray[i] > maxPrice) { maxPrice = priceArray[i]; maxId = idArray[i]; }
                if (priceArray[i] < minPrice) { minPrice = priceArray[i]; minId = idArray[i]; }
                if (IsStale((today - dates[i]).TotalDays)) stale++;
            }
            avgPrice = sum / n;   // n > 0 гарантовано перевіркою вище
        }

        // Пункт 11: виводить підсумки, отримані від CalcSummary
        static void ShowSummary()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє, підсумків немає.");
                return;
            }

            CalcSummary(prices, ids, deliveryDates, count, DateTime.Today,
                        out int total, out int stale,
                        out double maxPrice, out int maxId,
                        out double minPrice, out int minId,
                        out double avgPrice);

            Console.WriteLine($"Кількість записів:            {total}");
            Console.WriteLine($"Залежалих (понад {StaleDays} днів): {stale}");
            Console.WriteLine($"Найбільша ціна:               {maxPrice:F2} грн (позиція №{maxId})");
            Console.WriteLine($"Найменша ціна:                {minPrice:F2} грн (позиція №{minId})");
            Console.WriteLine($"Середня ціна:                 {avgPrice:F2} грн");
        }


        // ---------- Лабораторна 12: довідник видів ----------

        // Код у назву; для невідомого коду — заглушка, а не падіння
        static string CategoryName(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id) return catNames[i];
            }
            return "(невідома)";
        }

        // Код у позицію довідника або -1
        static int CategoryIndex(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id) return i;
            }
            return -1;
        }

        static int CountActiveCategories()
        {
            int result = 0;
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i]) result++;
            }
            return result;
        }

        // Єдине місце запису в масиви довідника; назва вже перевірена
        static void AddCategoryRecord(string name)
        {
            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;
            catCount++;
            nextCatId++;
            dirty = true;
        }

        // Пошук назви без урахування регістру: позиція або -1
        static int FindCategoryByName(string name)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catNames[i].ToLower() == name.ToLower()) return i;
            }
            return -1;
        }

        // Для тестових даних: гарантує наявність 8 видів (код за назвою не плутається)
        static bool EnsureDefaultCategories()
        {
            string[] defaults = { "Троянди", "Тюльпани", "Хризантеми", "Орхідеї",
                                  "Лілії", "Гербери", "Півонії", "Фікуси" };
            for (int d = 0; d < defaults.Length; d++)
            {
                if (FindCategoryByName(defaults[d]) != -1) continue;
                if (catCount == CatCapacity)
                {
                    Console.WriteLine("Довідник заповнений, тестові дані не додано.");
                    return false;
                }
                AddCategoryRecord(defaults[d]);
            }
            return true;
        }

        // Код виду за назвою (для тестових даних; вид гарантовано існує)
        static int KindId(string name)
        {
            return catIds[FindCategoryByName(name)];
        }

        // Пункт 12: перегляд довідника з позначкою активності
        static void PrintCategories()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            Console.WriteLine($"{"Код",4}  {"Назва",-13}{"Стан",-10}");
            Console.WriteLine(new string('-', 29));
            for (int i = 0; i < catCount; i++)
            {
                Console.WriteLine($"{catIds[i],4}  {catNames[i],-13}{(catActive[i] ? "активний" : "вимкнений"),-10}");
            }
        }

        // Пункт 13: додавання виду з перевіркою унікальності назви
        static void AddCategory()
        {
            if (!RequireAdmin()) return;   // захист у самому методі, а не лише в меню

            if (catCount == CatCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }
            string name = ReadName("Назва виду (до 12 символів): ", 12);
            if (FindCategoryByName(name) != -1)
            {
                Console.WriteLine("Такий вид уже є.");
                return;
            }
            AddCategoryRecord(name);
            Console.WriteLine($"Додано вид №{catIds[catCount - 1]}: {name}.");
        }

        // Пункт 14: вимкнення/увімкнення замість видалення — старі записи не втрачають назву
        static void ToggleCategory()
        {
            if (!RequireAdmin()) return;   // захист у самому методі, а не лише в меню

            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            PrintCategories();
            int id = ReadInt("Код виду: ", 1, int.MaxValue);
            int index = CategoryIndex(id);
            if (index == -1)
            {
                Console.WriteLine($"Виду №{id} немає.");
                return;
            }
            catActive[index] = !catActive[index];
            dirty = true;
            Console.WriteLine($"Вид «{catNames[index]}» тепер {(catActive[index] ? "активний" : "вимкнений")}.");
        }

        // Показує активні види й питає код, доки той не буде активним.
        // current >= 0 (редагування): порожній Enter лишає поточний код.
        static int PickCategory(int current)
        {
            Console.WriteLine("Доступні види:");
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i]) Console.WriteLine($"  {catIds[i]} — {catNames[i]}");
            }
            while (true)
            {
                string hint = current >= 0 ? $" [{current}]" : "";
                Console.Write($"Код виду{hint}: ");
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0 && current >= 0) return current;
                if (!int.TryParse(text, out int id))
                {
                    Console.WriteLine("Помилка: потрібне ціле число.");
                    continue;
                }
                int index = CategoryIndex(id);
                if (index == -1)
                    Console.WriteLine("Помилка: такого виду немає в довіднику.");
                else if (!catActive[index] && id != current)
                    Console.WriteLine("Помилка: цей вид вимкнено.");
                else
                    return id;
            }
        }

        // ---------- Лабораторна 12: зведена таблиця ----------

        // Рядки — види довідника, стовпці — місяці року завозу.
        // mode 1 — кількість позицій, mode 2 — сума штук (quantities). Нічого не виводить.
        // skipped — скільки записів не потрапило в таблицю (інший рік або невідомий вид).
        static int[,] BuildGrid(int mode, int year, out int skipped)
        {
            int[,] grid = new int[catCount, 12];
            skipped = 0;
            for (int k = 0; k < count; k++)
            {
                int row = CategoryIndex(kindIds[k]);
                int col = deliveryDates[k].Month - 1;   // місяць 1..12 → індекс 0..11
                if (row < 0 || deliveryDates[k].Year != year)
                {
                    skipped++;
                    continue;
                }
                grid[row, col] += mode == 1 ? 1 : quantities[k];
            }
            return grid;
        }

        // Виведення сітки з підсумками рядків, стовпців і загальним; повертає
        // суму підсумків рядків і суму підсумків стовпців для перевірки
        static void PrintGrid(int[,] grid, out int sumOfRowTotals, out int sumOfColTotals)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            int[] colTotals = new int[cols];
            int grandTotal = 0;
            sumOfRowTotals = 0;

            Console.Write($"{"Вид",-14}");
            for (int j = 0; j < cols; j++) Console.Write($"{MonthNames[j],6}");
            Console.WriteLine($"{"Разом",8}");
            Console.WriteLine(new string('-', 14 + 6 * cols + 8));

            for (int i = 0; i < rows; i++)
            {
                int rowTotal = 0;   // свій для кожного рядка
                string label = catNames[i] + (catActive[i] ? "" : "*");
                Console.Write($"{label,-14}");
                for (int j = 0; j < cols; j++)
                {
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                    Console.Write($"{grid[i, j],6}");
                }
                Console.WriteLine($"{rowTotal,8}");
                grandTotal += rowTotal;
                sumOfRowTotals += rowTotal;
            }

            Console.WriteLine(new string('-', 14 + 6 * cols + 8));
            Console.Write($"{"Разом",-14}");
            sumOfColTotals = 0;
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{colTotals[j],6}");
                sumOfColTotals += colTotals[j];
            }
            Console.WriteLine($"{grandTotal,8}");
        }

        // Пункт 15: запитує рік, показує таблицю й дає перемкнути режим
        static void ShowPivot()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній, таблицю будувати нема з чого.");
                return;
            }
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            int year = ReadInt($"Рік завозу (2000-{DateTime.Today.Year}): ", 2000, DateTime.Today.Year);
            int mode = ReadInt("Режим: 1 — кількість позицій, 2 — кількість штук: ", 1, 2);

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine($"Зведена таблиця за {year} р.: {(mode == 1 ? "кількість позицій" : "кількість штук")}");
                int[,] grid = BuildGrid(mode, year, out int skipped);
                PrintGrid(grid, out int rowSum, out int colSum);

                Console.WriteLine($"\nПеревірка: сума підсумків рядків = {rowSum}, стовпців = {colSum} — " +
                                  (rowSum == colSum ? "збіглися." : "НЕ збіглися, помилка в обході!"));
                if (skipped > 0) Console.WriteLine($"Поза таблицею (інший рік або невідомий вид): {skipped}.");
                Console.WriteLine("* — вид вимкнено (старі записи лишаються).");

                Console.Write("\nПеремкнути режим? (так/ні): ");
                if ((Console.ReadLine() ?? "").Trim().ToLower() != "так") return;
                mode = mode == 1 ? 2 : 1;
            }
        }

        // ---------- Лабораторна 14: коди символів і пароль ----------

        // Дослід: для кожного символу — код Unicode і кількість байтів у UTF-8.
        // Емодзі в C# — це два char (сурогатна пара), тому беремо їх разом як один символ.
        static void ShowCharCodes(string text)
        {
            Console.WriteLine($"{"Символ",-8}{"Код",10}{"Байтів UTF-8",16}");
            Console.WriteLine(new string('-', 34));
            int symbols = 0;
            int i = 0;
            while (i < text.Length)
            {
                int size = char.IsSurrogatePair(text, i) ? 2 : 1;
                string symbol = text.Substring(i, size);
                int code = size == 2 ? char.ConvertToUtf32(text[i], text[i + 1]) : (int)text[i];
                string shown = symbol == " " ? "пробіл" : symbol;
                Console.WriteLine($"{shown,-8}{code,10}{Encoding.UTF8.GetByteCount(symbol),16}");
                symbols++;
                i += size;
            }
            Console.WriteLine(new string('-', 34));
            Console.WriteLine($"Символів: {symbols}; Length (char): {text.Length}; байтів у UTF-8: {Encoding.UTF8.GetByteCount(text)}");
        }

        // Пункт 16: вводить рядок і показує таблицю кодів
        static void CharExperiment()
        {
            string text = ReadText("Рядок для досліду (до 40 символів): ", 40);
            Console.WriteLine();
            ShowCharCodes(text);
        }

        // Відбиток пароля: число, порахване з кодів символів. Множення на 31
        // робить результат залежним від порядку символів («абв» ≠ «вба»).
        // Навчальний варіант, не криптографічний захист.
        static int PasswordHash(string password)
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];   // переповнення int тут нормальне
            }
            return hash;
        }

        // Введення пароля без показу: замість символів — зірочки
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);   // true — не показувати клавішу
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");   // крок назад, пробіл поверх зірочки, крок назад
                    }
                    continue;
                }
                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // ---------- Лабораторна 14: користувачі ----------

        // Єдине місце запису в масиви користувачів
        static void AddUserRecord(string login, int hash, string fullName, string role)
        {
            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = hash;
            fullNames[userCount] = fullName;
            roles[userCount] = role;
            userActive[userCount] = true;
            userCount++;   // лише після всіх присвоєнь
            nextUserId++;
            dirty = true;
        }

        // При порожньому сховищі програма сама створює першого адміністратора,
        // інакше в порожній програмі було б неможливо увійти
        static void EnsureAdmin()
        {
            if (userCount > 0) return;
            AddUserRecord("admin", PasswordHash("admin123"), "Адміністратор", RoleAdmin);
            Console.WriteLine("Створено першого адміністратора: логін admin, пароль admin123 (змініть пароль).");
        }

        // Реєстрація: логін унікальний без урахування регістру, пароль від 4 символів,
        // роль завжди «користувач» (її не питають, щоб ніхто не зробив себе адміністратором)
        static bool Register()
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }
            string login = ReadText("Логін (3-20 символів): ", 3, 20);
            if (login.Contains(' ') || login.Contains(';'))
            {
                Console.WriteLine("Логін не може містити пробіли та символ «;».");
                return false;
            }
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower())
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }
            string password = ReadPassword("Пароль (від 4 символів): ");
            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }
            string fullName = ReadName("Прізвище та ім'я: ", 40);
            AddUserRecord(login, PasswordHash(password), fullName, RoleUser);
            Console.WriteLine($"Користувача {login} створено.");
            return true;
        }

        // Перевірка ролі: сховати пункт меню мало, метод відмовляє сам
        static bool RequireAdmin()
        {
            if (currentUser < 0)
            {
                Console.WriteLine("Спершу увійдіть.");
                return false;
            }
            if (roles[currentUser] != RoleAdmin)
            {
                Console.WriteLine("Доступ заборонено: дія лише для адміністратора.");
                return false;
            }
            return true;
        }

        // Пункт 17: поточний пароль, потім двічі новий
        static void ChangePassword()
        {
            if (currentUser < 0)
            {
                Console.WriteLine("Спершу увійдіть.");
                return;
            }
            string current = ReadPassword("Поточний пароль: ");
            if (PasswordHash(current) != hashes[currentUser])
            {
                Console.WriteLine("Поточний пароль неправильний.");
                return;
            }
            string first = ReadPassword("Новий пароль (від 4 символів): ");
            if (first.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return;
            }
            string second = ReadPassword("Новий пароль ще раз: ");
            if (first != second)
            {
                Console.WriteLine("Паролі не збіглися, пароль не змінено.");
                return;
            }
            hashes[currentUser] = PasswordHash(first);
            dirty = true;
            Console.WriteLine("Пароль змінено.");
        }

        // ---------- Лабораторна 15: збереження й завантаження ----------
        // Формат: один запис = один рядок, поля через «;», дата дд.мм.рррр, дробове з крапкою, bool як 1/0.
        // records.txt:    код;назва;код виду;висота;ціна;кількість;дата завозу;полив
        // categories.txt: код;назва;активний
        // users.txt:      код;логін;відбиток пароля;прізвище та ім'я;роль;активний

        const string RecordsFile = "records.txt";
        const string CategoriesFile = "categories.txt";
        const string UsersFile = "users.txt";

        // Шлях до файлу в папці програми (bin\Debug\...), а не поруч із кодом
        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        static void ShowFilePaths()
        {
            Console.WriteLine("Файли даних:");
            Console.WriteLine("  " + PathTo(RecordsFile));
            Console.WriteLine("  " + PathTo(CategoriesFile));
            Console.WriteLine("  " + PathTo(UsersFile));
        }

        // Роздільник усередині тексту зіпсував би рядок, тому при записі міняємо його на кому
        static string Clean(string value)
        {
            return value.Replace(';', ',');
        }

        static bool SaveRecords()
        {
            string[] lines = new string[count];   // count, а не Capacity — інакше у файлі будуть порожні рядки
            for (int i = 0; i < count; i++)
            {
                lines[i] = ids[i] + ";"
                         + Clean(names[i]) + ";"
                         + kindIds[i] + ";"
                         + Clean(heights[i]) + ";"
                         + prices[i].ToString(CultureInfo.InvariantCulture) + ";"
                         + quantities[i] + ";"
                         + deliveryDates[i].ToString("dd.MM.yyyy") + ";"
                         + (needsWater[i] ? "1" : "0");
            }
            try
            {
                File.WriteAllLines(PathTo(RecordsFile), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено записів: {count}.");
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Console.WriteLine($"Не вдалося зберегти записи: {e.Message}");
                return false;
            }
        }

        static bool SaveCategories()
        {
            string[] lines = new string[catCount];
            for (int i = 0; i < catCount; i++)
            {
                lines[i] = catIds[i] + ";" + Clean(catNames[i]) + ";" + (catActive[i] ? "1" : "0");
            }
            try
            {
                File.WriteAllLines(PathTo(CategoriesFile), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено видів: {catCount}.");
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Console.WriteLine($"Не вдалося зберегти довідник: {e.Message}");
                return false;
            }
        }

        static bool SaveUsers()
        {
            string[] lines = new string[userCount];
            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";"
                         + hashes[i].ToString(CultureInfo.InvariantCulture) + ";"
                         + Clean(fullNames[i]) + ";" + roles[i] + ";" + (userActive[i] ? "1" : "0");
            }
            try
            {
                File.WriteAllLines(PathTo(UsersFile), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено користувачів: {userCount}.");
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Console.WriteLine($"Не вдалося зберегти користувачів: {e.Message}");
                return false;
            }
        }

        // Усі три сутності одним викликом; ознаку змін скидаємо, лише якщо все вдалося
        static bool SaveAll()
        {
            bool ok = SaveCategories();
            ok = SaveUsers() && ok;
            ok = SaveRecords() && ok;
            if (ok) dirty = false;
            return ok;
        }

        static void LoadCategories()
        {
            string path = PathTo(CategoriesFile);
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл довідника не знайдено, починаємо з порожнього довідника.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            catCount = 0;   // інакше завантаження додасть види до наявних
            nextCatId = 1;
            int skipped = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;   // порожній останній рядок
                if (catCount == CatCapacity)
                {
                    Console.WriteLine("Довідник переповнений, решту рядків пропущено.");
                    break;
                }
                string[] parts = lines[i].Split(';');
                if (parts.Length != 3) { skipped++; continue; }   // битий рядок
                if (!int.TryParse(parts[0], out int id) || parts[1].Length == 0 ||
                    (parts[2] != "1" && parts[2] != "0"))
                {
                    skipped++;
                    continue;
                }
                catIds[catCount] = id;
                catNames[catCount] = parts[1];
                catActive[catCount] = parts[2] == "1";
                catCount++;
                if (id >= nextCatId) nextCatId = id + 1;   // нові коди не повторять завантажені
            }
            Console.WriteLine($"Довідник: завантажено {catCount}, пропущено битих рядків: {skipped}.");
        }

        static void LoadUsers()
        {
            string path = PathTo(UsersFile);
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл користувачів не знайдено, починаємо з порожнього списку.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            userCount = 0;
            nextUserId = 1;
            int skipped = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (userCount == UserCapacity)
                {
                    Console.WriteLine("Список користувачів переповнений, решту рядків пропущено.");
                    break;
                }
                string[] parts = lines[i].Split(';');
                if (parts.Length != 6) { skipped++; continue; }
                if (!int.TryParse(parts[0], out int id) || parts[1].Length == 0 ||
                    !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hash) ||
                    parts[3].Length == 0 ||
                    (parts[4] != RoleUser && parts[4] != RoleAdmin) ||
                    (parts[5] != "1" && parts[5] != "0"))
                {
                    skipped++;
                    continue;
                }
                userIds[userCount] = id;
                logins[userCount] = parts[1];
                hashes[userCount] = hash;
                fullNames[userCount] = parts[3];
                roles[userCount] = parts[4];
                userActive[userCount] = parts[5] == "1";
                userCount++;
                if (id >= nextUserId) nextUserId = id + 1;
            }
            Console.WriteLine($"Користувачі: завантажено {userCount}, пропущено битих рядків: {skipped}.");
        }

        // Записи завантажують ПІСЛЯ довідника: код виду звіряється з довідником
        static void LoadRecords()
        {
            string path = PathTo(RecordsFile);
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл записів не знайдено, починаємо з порожнього сховища.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            count = 0;   // без цього записи додалися б до наявних і подвоїлися
            nextId = 1;
            int skipped = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;   // порожній останній рядок — не запис
                if (count == Capacity)
                {
                    Console.WriteLine("Сховище переповнене, решту рядків пропущено.");
                    break;
                }
                string[] parts = lines[i].Split(';');
                if (parts.Length != 8) { skipped++; continue; }   // неповний рядок не обвалить parts[7]
                if (!int.TryParse(parts[0], out int id) || parts[1].Length == 0 ||
                    !int.TryParse(parts[2], out int kindId) || CategoryIndex(kindId) == -1 ||
                    !double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double price) ||
                    !int.TryParse(parts[5], out int quantity) ||
                    !DateTime.TryParseExact(parts[6], "dd.MM.yyyy", CultureInfo.InvariantCulture,
                                            DateTimeStyles.None, out DateTime date) ||
                    (parts[7] != "1" && parts[7] != "0"))
                {
                    skipped++;
                    continue;
                }
                ids[count] = id;
                names[count] = parts[1];
                kindIds[count] = kindId;
                heights[count] = parts[3];
                prices[count] = price;
                quantities[count] = quantity;
                deliveryDates[count] = date;
                needsWater[count] = parts[7] == "1";
                count++;
                if (id >= nextId) nextId = id + 1;
            }
            Console.WriteLine($"Записи: завантажено {count}, пропущено битих рядків: {skipped}.");
        }

        // ---------- Лабораторна 16: обмін даними у форматі CSV ----------

        const string CsvSeparator = ";";   // українські Excel і LibreOffice чекають «;», бо кома в них десяткова
        const string CsvFile = "records.csv";
        const int CsvFields = 8;           // стільки полів має рядок запису
        const int MaxCsvParts = 16;        // розмір буфера для розбору рядка

        // Значення з роздільником, лапками чи переносом беремо в лапки.
        // Порядок: спершу подвоюємо внутрішні лапки, потім огортаємо.
        static string Escape(string value)
        {
            if (value == null) return "";
            bool needQuotes = value.Contains(CsvSeparator)
                || value.Contains("\"")
                || value.Contains("\n")
                || value.Contains("\r");
            if (!needQuotes) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        static string AskFileName()
        {
            Console.Write($"Ім'я файлу (Enter — {CsvFile}): ");
            string text = (Console.ReadLine() ?? "").Trim();
            return text.Length == 0 ? CsvFile : text;
        }

        // Пункт 20
        static void CsvMenu()
        {
            Console.WriteLine("1 — експорт записів у CSV");
            Console.WriteLine("2 — імпорт записів з CSV");
            Console.WriteLine("0 — назад");
            string choice = Console.ReadLine();
            if (choice == "1") ExportCsv();
            else if (choice == "2") ImportCsv();
        }

        static void ExportCsv()
        {
            if (count == 0)
            {
                Console.WriteLine("Немає записів для вивантаження.");
                return;
            }
            string path = PathTo(AskFileName());
            string[] lines = new string[count + 1];   // +1 — рядок під заголовок
            lines[0] = string.Join(CsvSeparator, "Код", "Назва", "Код виду", "Висота",
                                   "Ціна", "Кількість", "Дата завозу", "Потребує поливу");
            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(CsvSeparator,
                    ids[i].ToString(),
                    Escape(names[i]),
                    kindIds[i].ToString(),
                    Escape(heights[i]),
                    prices[i].ToString("F2", CultureInfo.InvariantCulture),
                    quantities[i].ToString(),
                    deliveryDates[i].ToString("dd.MM.yyyy"),
                    needsWater[i] ? "1" : "0");
            }
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Вивантажено записів: {count}");
                Console.WriteLine($"Файл: {path}");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine($"Такої папки не існує: {path}");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на запис у цей файл або папку (або вказано папку замість файлу).");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel.");
            }
        }

        // Розбирає один рядок CSV з урахуванням лапок у буфер parts.
        // Повертає кількість полів; -1 — лапки не закрито.
        static int SplitCsvLine(string line, string[] parts)
        {
            int n = 0;
            StringBuilder cur = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }   // «""» — одна лапка
                        else inQuotes = false;
                    }
                    else cur.Append(ch);
                }
                else if (ch == '"') inQuotes = true;
                else if (ch == CsvSeparator[0])
                {
                    if (n < parts.Length) parts[n] = cur.ToString();
                    n++;
                    cur.Clear();
                }
                else cur.Append(ch);
            }
            if (inQuotes) return -1;
            if (n < parts.Length) parts[n] = cur.ToString();
            return n + 1;
        }

        // Читає файл; null — не вдалося (причину вже показано)
        static string[] ReadCsvLines(string path)
        {
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Файл не знайдено: {path}");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine($"Такої папки не існує: {path}");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на читання (або вказано папку замість файлу).");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати файл: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel.");
            }
            return null;
        }

        static void ImportCsv()
        {
            string[] lines = ReadCsvLines(PathTo(AskFileName()));
            if (lines == null) return;

            bool replace = false;
            replace = ReadBool("Замінити всі наявні записи прочитаними? (так — замінити, ні — додати): ");
            if (replace)
            {
                count = 0;       // чистимо лише після того, як файл успішно прочитано
                nextId = 1;
                dirty = true;
            }

            string[] parts = new string[MaxCsvParts];
            string[] problems = new string[lines.Length];   // відкинуті рядки з причинами
            int read = 0, accepted = 0, rejected = 0, outside = 0;

            // Заголовок: перший непорожній рядок, у якого перше поле — не число
            int start = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                int fields = SplitCsvLine(lines[i], parts);
                if (fields >= 1 && !int.TryParse(parts[0].Trim(), out int firstNumber))
                {
                    start = i + 1;
                    Console.WriteLine("Заголовок пропущено.");
                }
                break;
            }

            for (int i = start; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;   // порожній рядок — не запис
                read++;
                if (count == Capacity)
                {
                    outside++;   // лічимо, скільки рядків не вмістилося
                    continue;
                }

                int n = SplitCsvLine(lines[i], parts);
                int id = 0, kindId = 0, quantity = 0;
                double price = 0;
                DateTime date = DateTime.MinValue;
                string reason = null;

                if (n == -1) reason = "не закрито лапки";
                else if (n != CsvFields) reason = $"полів {n} замість {CsvFields}";
                else if (!int.TryParse(parts[0].Trim(), out id)) reason = $"код «{parts[0]}» не є числом";
                else if (parts[1].Trim().Length == 0) reason = "порожня назва";
                else if (parts[1].Trim().Length > MaxName) reason = $"назва довша за {MaxName} символів";
                else if (!int.TryParse(parts[2].Trim(), out kindId)) reason = $"код виду «{parts[2]}» не є числом";
                else if (CategoryIndex(kindId) == -1) reason = $"виду з кодом {kindId} немає в довіднику";
                else if (!double.TryParse(parts[4].Trim(), NumberStyles.AllowDecimalPoint,
                                          CultureInfo.InvariantCulture, out price)) reason = $"ціна «{parts[4]}» не є числом";
                else if (price > MaxPrice) reason = $"ціна {price} більша за {MaxPrice}";
                else if (!int.TryParse(parts[5].Trim(), out quantity)) reason = $"кількість «{parts[5]}» не є числом";
                else if (quantity < 0 || quantity > MaxQuantity) reason = $"кількість {quantity} поза межами 0–{MaxQuantity}";
                else if (!DateTime.TryParseExact(parts[6].Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture,
                                                 DateTimeStyles.None, out date)) reason = $"дата «{parts[6]}» не існує або не у форматі дд.мм.рррр";
                else if (date > DateTime.Today) reason = $"дата {parts[6]} у майбутньому";
                else if (parts[7].Trim() != "1" && parts[7].Trim() != "0") reason = $"«{parts[7]}» — очікується 1 або 0";

                if (reason != null)
                {
                    problems[rejected] = $"рядок {i + 1}: {reason}";
                    rejected++;
                    continue;
                }
                // код із файлу не використовуємо: AddRecord видає новий, тож дублів не буде
                AddRecord(parts[1].Trim(), kindId, parts[3].Trim(), price, quantity, date, parts[7].Trim() == "1");
                accepted++;
            }

            Console.WriteLine($"Прочитано рядків: {read}");
            Console.WriteLine($"Прийнято: {accepted}");
            Console.WriteLine($"Відкинуто: {rejected}");
            if (outside > 0)
                Console.WriteLine($"Не вмістилося (сховище на {Capacity} записів заповнене): {outside}");
            for (int i = 0; i < rejected; i++)
            {
                Console.WriteLine("  " + problems[i]);
            }
        }


        // Порядок важливий: довідник → користувачі → записи
        static void LoadAll()
        {
            LoadCategories();
            LoadUsers();
            LoadRecords();
            dirty = false;
        }

        static int FindUserByLogin(string login)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower()) return i;
            }
            return -1;
        }

        // Пункт 19; false — поточного користувача більше немає, потрібен повторний вхід
        static bool LoadFromMenu()
        {
            if (!RequireAdmin()) return true;
            if (dirty && !ReadBool("Є незбережені зміни, вони пропадуть. Продовжити? (так/ні): "))
            {
                Console.WriteLine("Скасовано.");
                return true;
            }
            string login = logins[currentUser];
            LoadAll();
            EnsureAdmin();
            dirty = false;
            int index = FindUserByLogin(login);
            if (index == -1 || roles[index] != RoleAdmin)
            {
                Console.WriteLine("Вашого облікового запису в завантажених даних немає (або роль змінилася). Увійдіть знову.");
                return false;
            }
            currentUser = index;   // індекси користувачів могли змінитися
            return true;
        }

        // При виході: якщо після останнього збереження щось змінювалося — питаємо
        static void AskSaveOnExit()
        {
            if (!dirty) return;
            if (ReadBool("Є незбережені зміни. Зберегти перед виходом? (так/ні): "))
            {
                SaveAll();
            }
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

        // Лабораторна 13: нормалізація тексту. Рядок незмінний, тому результат
        // треба повертати й присвоювати: Trim прибирає краї, цикл стискає
        // подвійні пробіли всередині (за один прохід три пробіли стають двома).
        static string Normalize(string input)
        {
            if (input == null) return "";
            string result = input.Trim();
            while (result.Contains("  "))
            {
                result = result.Replace("  ", " ");
            }
            return result;
        }

        // Те саме з нижньою межею довжини
        static string ReadText(string prompt, int minLen, int maxLen)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                if (text.Length < minLen || text.Length > maxLen)
                    Console.WriteLine($"Помилка: від {minLen} до {maxLen} символів.");
                else
                    return text;
            }
        }

        // Рядок: не порожній після нормалізації, не довший за maxLen
        static string ReadText(string prompt, int maxLen)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0)
                {
                    Console.WriteLine("Помилка: рядок не може бути порожнім.");
                }
                else if (text.Length > maxLen)
                {
                    Console.WriteLine($"Помилка: не більше {maxLen} символів.");
                }
                else
                {
                    return text;
                }
            }
        }

        // Перевірка за змістом: літери, пробіли, дефіси й апострофи; щонайменше дві літери.
        // Дефіс і апостроф дозволені окремо, бо інакше «Пилип'юк» чи «Петренко-Коваль» не пройдуть.
        static bool LooksLikeName(string value)
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];                 // char порівнюємо з 'а', а не з "а"
                if (char.IsLetter(c)) letters++;
                else if (c != ' ' && c != '-' && c != '\'' && c != '’') return false;
            }
            return letters >= 2;
        }

        // Назва: нормалізація + довжина + перевірка за змістом
        static string ReadName(string prompt, int maxLen)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0)
                    Console.WriteLine("Помилка: рядок не може бути порожнім.");
                else if (text.Length > maxLen)
                    Console.WriteLine($"Помилка: не більше {maxLen} символів.");
                else if (!LooksLikeName(text))
                    Console.WriteLine("Помилка: лише літери, пробіли, дефіси й апострофи, щонайменше дві літери.");
                else
                    return text;
            }
        }

        // Те саме для редагування: порожній ввід лишає поточне значення
        static string EditName(string prompt, string current, int maxLen)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0) return current;
                if (text.Length > maxLen)
                    Console.WriteLine($"Помилка: не більше {maxLen} символів.");
                else if (!LooksLikeName(text))
                    Console.WriteLine("Помилка: лише літери, пробіли, дефіси й апострофи, щонайменше дві літери.");
                else
                    return text;
            }
        }

        // Дата у форматі дд.мм.рррр, не пізніше за сьогодні
        static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                if (text != null &&
                    DateTime.TryParseExact(text.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture,
                                           DateTimeStyles.None, out DateTime value) &&
                    value <= DateTime.Today)
                {
                    return value;
                }
                Console.WriteLine("Помилка: дата у форматі дд.мм.рррр, не пізніше за сьогоднішню.");
            }
        }

        // «так» / «ні» без урахування регістру
        static bool ReadBool(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text == "так") return true;
                if (text == "ні") return false;
                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }
    }
}
