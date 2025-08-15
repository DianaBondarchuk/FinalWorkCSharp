using System.Text.Json;
using System.Text;

namespace FinalWorkCSharp
{
    //Тип словника
    enum DictionaryType
    {
        EngUkr = 1,
        UkrEng = 2
    }

    //Запис словника
    class Entry
    {
        public string Word { get; set; }
        public List<string> Translations { get; set; }

        public Entry() { }

        public Entry(string word, params string[] translations)
        {
            Word = word;
            Translations = new List<string>(translations ?? Array.Empty<string>());
        }

        public override string ToString()
        {
            return $"Word: {Word}\nTranslations: {string.Join(", ", Translations)}";
        }
    }

    //Основний клас словника
    class BilingualDictionary
    {
        DictionaryType type;
        Dictionary<string, List<string>> data;

        public DictionaryType Type => type;
        public int Count => data.Count;

        public BilingualDictionary(DictionaryType type)
        {
            this.type = type;
            // Ініціалізація словника з порівнянням ключів без врахування регістру
            data = new Dictionary<string, List<string>>(StringComparer.InvariantCultureIgnoreCase);
        }

        // Індексатор для доступу до перекладів за словом
        public List<string> this[string word]
        {
            get
            {
                if (string.IsNullOrWhiteSpace(word))
                    throw new ArgumentException("Word is empty.");
                // Повертає копію списку перекладів, або null, якщо слово не знайдено
                return data.TryGetValue(word, out var list) ? new List<string>(list) : null;
            }
        }

        public void AddWord(string word, params string[] translations)
        {
            if (string.IsNullOrWhiteSpace(word))
                throw new ArgumentException("Word is empty.");

            if (translations == null || translations.Length == 0)
                throw new ArgumentException("Need at least one translation.");

            if (!data.TryAdd(word, new List<string>(translations)))
                throw new InvalidOperationException("This word already exists.");
        }

        public void AddTranslation(string word, string translation)
        {
            if (string.IsNullOrWhiteSpace(word) || string.IsNullOrWhiteSpace(translation))
                throw new ArgumentException("Word or translation is empty.");

            if (!data.TryGetValue(word, out var list))
                throw new KeyNotFoundException("Word not found.");

            if (list.Contains(translation))
                throw new InvalidOperationException("This translation already exists.");

            list.Add(translation);
        }

        public void ReplaceWord(string oldWord, string newWord)
        {
            if (!data.TryGetValue(oldWord, out var list))
                throw new KeyNotFoundException("Old word not found.");

            if (data.ContainsKey(newWord))
                throw new InvalidOperationException("New word already exists.");

            data.Remove(oldWord);
            data[newWord] = list;
        }

        public void ReplaceTranslation(string word, string oldTranslation, string newTranslation)
        {
            if (!data.TryGetValue(word, out var list))
                throw new KeyNotFoundException("Word not found.");

            int i = list.IndexOf(oldTranslation);
            if (i == -1)
                throw new KeyNotFoundException("Old translation not found.");

            if (list.Contains(newTranslation))
                throw new InvalidOperationException("New translation already exists.");

            list[i] = newTranslation;
        }

        public void RemoveWord(string word)
        {
            if (!data.Remove(word))
                throw new KeyNotFoundException("Word not found.");
        }

        public void RemoveTranslation(string word, string translation)
        {
            if (!data.TryGetValue(word, out var list))
                throw new KeyNotFoundException("Word not found.");

            if (list.Count <= 1)
                throw new InvalidOperationException("Cannot remove the last translation.");

            if (!list.Remove(translation))
                throw new KeyNotFoundException("Translation not found.");
        }

        //Знайти переклади слова
        public List<string> Find(string word)
        {
            var res = this[word];
            if (res == null)
                throw new KeyNotFoundException("Word not found.");
            return res;
        }

        //Вивести весь словник на екран
        public void Print()
        {
            Console.WriteLine($"------ Dictionary : {Type} ------");
            foreach (var kv in data)
            {
                Console.WriteLine($"Word: {kv.Key}");
                Console.WriteLine($"Translations: {string.Join(", ", kv.Value)}");
                Console.WriteLine(new string('-', 30));
            }
            Console.WriteLine($"Total words: {Count}\n");
        }

        //Файли
        public void SaveToFile(string path)
        {
            var model = new PersistModel { Type = Type, Items = new List<Entry>() };
            foreach (var kv in data)
                model.Items.Add(new Entry(kv.Key, kv.Value.ToArray()));

            var json = JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true });
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public static BilingualDictionary LoadFromFile(string path)
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            var model = JsonSerializer.Deserialize<PersistModel>(json) ?? throw new InvalidDataException("Wrong file format.");

            var dict = new BilingualDictionary(model.Type);
            foreach (var e in model.Items)
                dict.AddWord(e.Word, e.Translations?.ToArray() ?? Array.Empty<string>());
            return dict;
        }

        // Експортувати одне слово у файл
        public void ExportWord(string word, string path)
        {
            var entry = new Entry(word, Find(word).ToArray());
            var json = JsonSerializer.Serialize(entry, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        // Модель для серіалізації словника
        public class PersistModel
        {
            public DictionaryType Type { get; set; }
            public List<Entry> Items { get; set; }
        }

    }


    internal class Program
    {
        // Шлях до папки, де будуть зберігатися файли словника
        const string DefaultDataDir = "data";

        // Назва файлу словника за замовчуванням
        const string DefaultFile = "dictionary.json";
        static void Main(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("Ласкаво прошу до моєЇ програми!!!!\n");
            // Оголошуємо змінну для словника; спочатку він відсутній (null)
            BilingualDictionary dict = null;
            // Переконуємося, що папка для збереження словника існує; якщо ні — створюємо її
            EnsureFolder();
            // Формуємо повний шлях до файлу словника за замовчуванням
            string defaultPath = Path.Combine(DefaultDataDir, DefaultFile);

            while (true)
            {
                try
                {
                    Console.WriteLine("=== Головне меню ===");
                    Console.WriteLine("1 - Створити словник");
                    Console.WriteLine("2 - Завантажити словник");
                    Console.WriteLine("3 - Зберегти словник");
                    Console.WriteLine("4 - Робота зі словником");
                    Console.WriteLine("0 - Вихід");
                    Console.Write("Вибір: ");
                    var choice = Console.ReadLine();
                    Console.WriteLine();

                    switch (choice)
                    {
                        case "1":
                            dict = CreateDictionary(ref dict);
                            Submenu(dict);
                            break;
                        case "2": dict = LoadDictionary(); break;
                        case "3": SaveDictionary(dict); break;
                        case "4":
                            if (dict == null)
                            {
                                Console.WriteLine("Спочатку створіть або завантажте словник.\n");
                                dict = CreateDictionary();
                            }
                            Submenu(dict);
                            break;
                        case "0":
                            Console.WriteLine("Дякую, що скористувалися моєю програмою. Вдалого дня!!!!");
                            return;
                        default: Console.WriteLine("Невірний вибір.\n"); break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Помилка] {ex.Message}\n");
                }
            }
        }


        static BilingualDictionary CreateDictionary(ref BilingualDictionary dict)
        {
            while (true)
            {
                Console.WriteLine("1 - Англо-український");
                Console.WriteLine("2 - Українсько-англійський");
                Console.Write("Вибір: ");
                var choice = Console.ReadLine();

                if (choice == "1") return new BilingualDictionary(DictionaryType.EngUkr);
                if (choice == "2") return new BilingualDictionary(DictionaryType.UkrEng);

                Console.WriteLine("Невірний тип словника. Спробуйте ще раз.\n");
            }
        }

        static BilingualDictionary CreateDictionary()
        {
            while (true)
            {
                Console.WriteLine("1 - Англо-український");
                Console.WriteLine("2 - Українсько-англійський");
                Console.Write("Вибір: ");
                var choice = Console.ReadLine();

                if (choice == "1") return new BilingualDictionary(DictionaryType.EngUkr);
                if (choice == "2") return new BilingualDictionary(DictionaryType.UkrEng);

                Console.WriteLine("Невірний тип словника. Спробуйте ще раз.\n");
            }
        }

        static BilingualDictionary LoadDictionary()
        {
            EnsureFolder();
            var path = Path.Combine(DefaultDataDir, DefaultFile);
            var dict = BilingualDictionary.LoadFromFile(path);
            dict.Print();
            Console.WriteLine("Словник завантажено.\n");
            return dict;
        }

        static void SaveDictionary(BilingualDictionary dict)
        {
            RequireDictionary(dict);
            EnsureFolder();
            var path = Path.Combine(DefaultDataDir, DefaultFile);
            dict.SaveToFile(path);
            Console.WriteLine("Словник збережено.\n");
        }

        static void Submenu(BilingualDictionary dict)
        {
            while (true)
            {
                Console.WriteLine("--- Робота зі словником ---");
                Console.WriteLine("1 - Додати слово");
                Console.WriteLine("2 - Додати переклад");
                Console.WriteLine("3 - Замінити слово");
                Console.WriteLine("4 - Замінити переклад");
                Console.WriteLine("5 - Видалити слово");
                Console.WriteLine("6 - Видалити переклад");
                Console.WriteLine("7 - Пошук перекладу");
                Console.WriteLine("8 - Експортувати слово");
                Console.WriteLine("9 - Показати словник");
                Console.WriteLine("0 - Назад");
                Console.Write("Вибір: ");
                var choice = Console.ReadLine()?.ToUpper();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": AddWord(dict); break;
                    case "2": AddTranslation(dict); break;
                    case "3": ReplaceWord(dict); break;
                    case "4": ReplaceTranslation(dict); break;
                    case "5": RemoveWord(dict); break;
                    case "6": RemoveTranslation(dict); break;
                    case "7": FindWord(dict); break;
                    case "8": ExportWord(dict); break;
                    case "9": dict.Print(); break;
                    case "0": return;
                    default: Console.WriteLine("Невірний пункт.\n"); break;
                }
            }
        }

        static void AddWord(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Переклади через кому: ");
            var tr = Console.ReadLine()?.Split(',', StringSplitOptions.RemoveEmptyEntries);
            dict.AddWord(w, tr ?? Array.Empty<string>());
            Console.WriteLine("Додано.\n");
        }

        static void AddTranslation(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Новий переклад: ");
            var tr = Console.ReadLine();
            dict.AddTranslation(w, tr);
            Console.WriteLine("Переклад додано.\n");
        }

        static void ReplaceWord(BilingualDictionary dict)
        {
            Console.Write("Старе слово: ");
            var oldW = Console.ReadLine();
            Console.Write("Нове слово: ");
            var newW = Console.ReadLine();
            dict.ReplaceWord(oldW, newW);
            Console.WriteLine("Слово замінено.\n");
        }

        static void ReplaceTranslation(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Старий переклад: ");
            var oldT = Console.ReadLine();
            Console.Write("Новий переклад: ");
            var newT = Console.ReadLine();
            dict.ReplaceTranslation(w, oldT, newT);
            Console.WriteLine("Переклад замінено.\n");
        }

        static void RemoveWord(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            dict.RemoveWord(w);
            Console.WriteLine("Слово видалено.\n");
        }

        static void RemoveTranslation(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Переклад для видалення: ");
            var tr = Console.ReadLine();
            dict.RemoveTranslation(w, tr);
            Console.WriteLine("Переклад видалено.\n");
        }

        static void FindWord(BilingualDictionary dict)
        {
            Console.Write("Слово для пошуку: ");
            var w = Console.ReadLine();
            var trs = dict.Find(w);
            Console.WriteLine($"Переклади: {string.Join(", ", trs)}\n");
        }

        static void ExportWord(BilingualDictionary dict)
        {
            Console.Write("Слово для експорту: ");
            var w = Console.ReadLine();
            EnsureFolder();
            dict.ExportWord(w, Path.Combine(DefaultDataDir, $"{w}.json"));
            Console.WriteLine("Експорт виконано.\n");
        }


        // Перевіряє, чи словник існує перед операцією.
        static void RequireDictionary(BilingualDictionary dict)
        {
            if (dict == null) throw new Exception("Створіть або завантажте словник.");
        }

        // Переконується, що папка для збереження словника існує.
        // Якщо папки немає, створює її.
        static void EnsureFolder() => Directory.CreateDirectory(DefaultDataDir);

        // Зчитує рядок з консолі і повертає його.
        // Якщо користувач нічого не ввів (рядок пустий або пробільний), повертає значення за замовчуванням.
        static string ReadOrDefault(string def)
        {
            var s = Console.ReadLine();
            return string.IsNullOrWhiteSpace(s) ? def : s;
        }
    }
}
