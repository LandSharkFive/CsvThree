using System.Globalization;

namespace CsvThree
{
    /// <summary>
    /// Represents a student record and exposes static CSV store helpers.
    /// </summary>
    public class Student
    {
        public int Id;
        public string FirstName;
        public string LastName;
        public string Phone;

        public static string HeaderLine = "Id,FirstName,LastName,Phone";

        /// <summary>
        /// Initializes a new <see cref="Student"/> with optional default values.
        /// </summary>
        public Student(int id = 0, string firstName = "", string lastName = "", string phone = "")
        {
            Id = id;
            FirstName = firstName;
            LastName = lastName;
            Phone = phone;
        }

        // Schema and conversion rules for reading and writing Student rows.
        public static CsvTableConfig<Student> CsvConfig { get; } = new()
        {
            HeaderLine = HeaderLine,
            ColumnCount = 4,
            GetId = s => s.Id,
            FromFields = fields => new Student(
                int.Parse(fields[0], CultureInfo.InvariantCulture),
                Util.Clean(fields[1]),
                Util.Clean(fields[2]),
                Util.Clean(fields[3])
            ),
            FormatRow = s => Format(s)
        };

        private static readonly CsvStore<Student> Store = new(CsvConfig);

        /// <summary>Loads all students from the specified CSV file.</summary>
        public static List<Student> Load(string path) => Store.Load(path);

        /// <summary>Writes all provided students to the specified CSV file.</summary>
        public static void Save(string path, IEnumerable<Student> rows) => Store.Save(path, rows);

        /// <summary>Formats a single Student into a sanitized CSV line.</summary>
        public static string Format(Student s) =>
            string.Join(',',
                s.Id.ToString(CultureInfo.InvariantCulture),
                Util.Clean(s.FirstName),
                Util.Clean(s.LastName),
                Util.Clean(s.Phone));

        /// <summary>Applies deletes and upserts to the students CSV file.</summary>
        public static void MergeById(string path, IEnumerable<int> deletedIds, IDictionary<int, Student> upserts)
            => Store.MergeById(path, deletedIds, upserts);

        /// <summary>Deletes students matching the specified Ids from the CSV file.</summary>
        public static void DeleteById(string path, IEnumerable<int> deletedIds)
            => Store.DeleteById(path, deletedIds);

        /// <summary>Inserts or updates students by Id in the CSV file.</summary>
        public static void UpsertById(string path, IDictionary<int, Student> upserts)
            => Store.UpsertById(path, upserts);

        /// <summary>Streams students in the CSV file that match the given predicate.</summary>
        public static IEnumerable<Student> Where(string path, Func<Student, bool> predicate)
            => Store.Where(path, predicate);

        /// <summary>Returns the first matching product in the CSV file, or default if none match.</summary>
        public static Student? FirstOrDefault(string path, Func<Student, bool> predicate)
            => Store.FirstOrDefault(path, predicate);

        /// <summary>Returns true if at least one student in the CSV file matches the given predicate.</summary>
        public static bool Any(string path, Func<Student, bool> predicate)
            => Store.Any(path, predicate);
    }
}
