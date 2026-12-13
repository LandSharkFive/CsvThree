using System.Globalization;

namespace CsvThree
{

    /// <summary>
    /// Represents a replacement part record and exposes static CSV store helpers.
    /// </summary>
    public class Part
    {
        public int Id;
        public string Sku;
        public string Name;
        public decimal Price;

        public static string HeaderLine = "Id,Sku,Name,Price";

        public Part(int id = 0, string sku = "", string name = "", decimal price = 0m)
        {
            Id = id;
            Sku = sku;
            Name = name;
            Price = price;
        }

        // Schema and conversion rules for reading and writing Part rows.
        public static CsvTableConfig<Part> CsvConfig { get; } = new()
        {
            HeaderLine = HeaderLine,
            ColumnCount = 4,
            GetId = p => p.Id,
            FromFields = fields => new Part(
                int.Parse(fields[0], CultureInfo.InvariantCulture),
                Util.Clean(fields[1]),
                Util.Clean(fields[2]),
                decimal.Parse(fields[3], CultureInfo.InvariantCulture)
            ),
            FormatRow = p => Format(p)
        };

        private static readonly CsvStore<Part> Store = new(CsvConfig);

        /// <summary>Loads all parts from the specified CSV file.</summary>
        public static List<Part> Load(string path) => Store.Load(path);

        /// <summary>Writes all provided parts to the specified CSV file.</summary>
        public static void Save(string path, IEnumerable<Part> rows) => Store.Save(path, rows);

        /// <summary>Formats a single Part into a sanitized CSV line.</summary>
        public static string Format(Part p) =>
            string.Join(',',
                p.Id.ToString(CultureInfo.InvariantCulture),
                Util.Clean(p.Sku),
                Util.Clean(p.Name),
                p.Price.ToString(CultureInfo.InvariantCulture));

        /// <summary>Applies deletes and upserts to the parts CSV file.</summary>
        public static void MergeById(string path, IEnumerable<int> deletedIds, IDictionary<int, Part> upserts)
            => Store.MergeById(path, deletedIds, upserts);

        /// <summary>Deletes parts matching the specified Ids from the CSV file.</summary>
        public static void DeleteById(string path, IEnumerable<int> deletedIds)
            => Store.DeleteById(path, deletedIds);

        /// <summary>Inserts or updates parts by Id in the CSV file.</summary>
        public static void UpsertById(string path, IDictionary<int, Part> upserts)
            => Store.UpsertById(path, upserts);

        /// <summary>Streams parts in the CSV file that match the given predicate.</summary>
        public static IEnumerable<Part> Where(string path, Func<Part, bool> predicate)
            => Store.Where(path, predicate);

        /// <summary>Returns the first matching part in the CSV file, or default if none match.</summary>
        public static Part? FirstOrDefault(string path, Func<Part, bool> predicate)
            => Store.FirstOrDefault(path, predicate);

        /// <summary>Returns true if at least one parts in the CSV file matches the given predicate.</summary>
        public static bool Any(string path, Func<Part, bool> predicate)
            => Store.Any(path, predicate);
    }
}