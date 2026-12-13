using System.Globalization;

namespace CsvThree
{

    /// <summary>
    /// Represents a product bundle/item and exposes static CSV store helpers.
    /// </summary>
    public class Product
    {
        public int Id;
        public string Code;
        public string Description;
        public decimal Price;
        public int StockQty;

        public static string HeaderLine = "Id,Code,Description,Price,StockQty";

        /// <summary>
        /// Initializes a new Product with optional default values.
        /// </summary>
        public Product(int id = 0, string code = "", string description = "", decimal price = 0m, int stockQty = 0)
        {
            Id = id;
            Code = code;
            Description = description;
            Price = price;
            StockQty = stockQty;
        }

        // Schema and conversion rules for reading and writing Product rows.
        public static CsvTableConfig<Product> CsvConfig { get; } = new()
        {
            HeaderLine = HeaderLine,
            ColumnCount = 5,
            GetId = p => p.Id,
            FromFields = fields => new Product(
                int.Parse(fields[0], CultureInfo.InvariantCulture),
                Util.Clean(fields[1]),
                Util.Clean(fields[2]),
                decimal.Parse(fields[3], CultureInfo.InvariantCulture),
                int.Parse(fields[4], CultureInfo.InvariantCulture)
            ),
            FormatRow = p => Format(p)
        };

        private static readonly CsvStore<Product> Store = new(CsvConfig);

        /// <summary>Loads all products from the specified CSV file.</summary>
        public static List<Product> Load(string path) => Store.Load(path);

        /// <summary>Writes all provided products to the specified CSV file.</summary>
        public static void Save(string path, IEnumerable<Product> rows) => Store.Save(path, rows);

        /// <summary>Formats a single Product into a sanitized CSV line.</summary>
        public static string Format(Product p) =>
            string.Join(',',
                p.Id.ToString(CultureInfo.InvariantCulture),
                Util.Clean(p.Code),
                Util.Clean(p.Description),
                p.Price.ToString(CultureInfo.InvariantCulture),
                p.StockQty.ToString(CultureInfo.InvariantCulture));

        /// <summary>Applies deletes and upserts to the products CSV file.</summary>
        public static void MergeById(string path, IEnumerable<int> deletedIds, IDictionary<int, Product> upserts)
            => Store.MergeById(path, deletedIds, upserts);

        /// <summary>Deletes products matching the specified Ids from the CSV file.</summary>
        public static void DeleteById(string path, IEnumerable<int> deletedIds)
            => Store.DeleteById(path, deletedIds);

        /// <summary>Inserts or updates products by Id in the CSV file.</summary>
        public static void UpsertById(string path, IDictionary<int, Product> upserts)
            => Store.UpsertById(path, upserts);

        /// <summary>Streams products in the CSV file that match the given predicate.</summary>
        public static IEnumerable<Product> Where(string path, Func<Product, bool> predicate)
            => Store.Where(path, predicate);

        /// <summary>Returns the first matching product in the CSV file, or default if none match.</summary>
        public static Product? FirstOrDefault(string path, Func<Product, bool> predicate)
            => Store.FirstOrDefault(path, predicate);

        /// <summary>Returns true if at least one product in the CSV file matches the given predicate.</summary>
        public static bool Any(string path, Func<Product, bool> predicate)
            => Store.Any(path, predicate);
    }
}