
using System.Globalization;
using System.Text;

namespace CsvThree
{
    public sealed class CsvStore<T>
    {
        private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
        private readonly CsvTableConfig<T> config;

        /// <summary>
        /// Initializes a CSV table store using the provided schema and row mapping config.
        /// </summary>
        public CsvStore(CsvTableConfig<T> config)
        {
            this.config = config;
        }


        // Splits a CSV line and validates column count before parsing.
        private string[] SplitFields(string line)
        {
            string[] fields = line.Split(',');
            if (fields.Length != config.ColumnCount)
            {
                throw new FormatException($"Expected {config.ColumnCount} columns. Line: {line}");
            }

            return fields;
        }

        // Extracts and parses the integer Id from the first CSV column.
        private int GetId(string line)
        {
            int sep = line.IndexOf(',');
            string token = sep >= 0 ? line[..sep] : line;
            return int.Parse(token, CultureInfo.InvariantCulture);
        }

        // Validates column count and maps a CSV data line to type T.
        private T ParseLine(string line)
        {
            string[] fields = SplitFields(line);

            try
            {
                return config.FromFields(fields);
            }
            catch (Exception ex)
            {
                throw new Exception($"{ex.Message} Line: {line}", ex);
            }
        }

        /// <summary>
        /// Loads all non-empty data rows from the CSV file, skipping the header line.
        /// Returns an empty list if the file does not exist.
        /// </summary>
        public List<T> Load(string path)
        {
            if (!File.Exists(path))
                return new List<T>();

            var result = new List<T>();
            using var reader = new StreamReader(path, Encoding.UTF8);

            if (reader.ReadLine() is null)
                return result;

            string? line;
            int lineNumber = 1;
            while ((line = reader.ReadLine()) is not null)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    result.Add(ParseLine(line));
                }
                catch (Exception ex) 
                {
                    throw new Exception($"Line {lineNumber}: {ex.Message}", ex);
                }
            }

            return result;
        }

        /// <summary>
        /// Writes a full header and row set to a temp file, then atomically replaces the target file.
        /// </summary>
        public void Save(string path, IEnumerable<T> rows)
        {
            string tempPath = path + ".tmp";

            using (var writer = new StreamWriter(tempPath, append: false, Utf8NoBom))
            {
                writer.WriteLine(config.HeaderLine);

                foreach (T row in rows)
                {
                    writer.WriteLine(config.FormatRow(row));
                }
            }

            File.Move(tempPath, path, overwrite: true);
        }

        /// <summary>
        /// Applies deletes first and upserts second against the CSV file on disk.
        /// </summary>
        public void MergeById(string path, IEnumerable<int> deletedIds, IDictionary<int, T> upserts)
        {
            DeleteById(path, deletedIds);
            UpsertById(path, upserts);
        }

        /// <summary>
        /// Streams the file to a temp file while dropping any rows whose Id is in deletedIds.
        /// </summary>
        public void DeleteById(string path, IEnumerable<int> deletedIds)
        {
            var deleteSet = new HashSet<int>(deletedIds);
            string tempPath = path + ".tmp";

            using (var writer = new StreamWriter(tempPath, append: false, Utf8NoBom))
            {
                if (File.Exists(path))
                {
                    using var reader = new StreamReader(path, Encoding.UTF8);
                    reader.ReadLine();
                    writer.WriteLine(config.HeaderLine);

                    string? line;
                    int lineNumber = 1;
                    while ((line = reader.ReadLine()) is not null)
                    {
                        lineNumber++;
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        int id;
                        try
                        {
                            id = GetId(line);
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Line {lineNumber}: {ex.Message} Line: {line}", ex);
                        }

                        if (!deleteSet.Contains(id))
                        {
                            writer.WriteLine(line);
                        }
                    }
                }
            }

            File.Move(tempPath, path, overwrite: true);
        }

        /// <summary>
        /// Updates matching rows in place (when formatted output differs) and appends new Ids at the end.
        /// </summary>
        public void UpsertById(string path, IDictionary<int, T> upserts)
        {
            var seenUpsertIds = new HashSet<int>();
            string tempPath = path + ".tmp";

            using (var writer = new StreamWriter(tempPath, append: false, Utf8NoBom))
            {
                if (File.Exists(path))
                {
                    using var reader = new StreamReader(path, Encoding.UTF8);
                    reader.ReadLine();
                    writer.WriteLine(config.HeaderLine);

                    string? line;
                    int lineNumber = 1;
                    while ((line = reader.ReadLine()) is not null)
                    {
                        lineNumber++;
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        int id;
                        try
                        {
                            id = GetId(line);
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"Line {lineNumber}: {ex.Message} Line: {line}", ex);
                        }

                        if (upserts.TryGetValue(id, out T? replacement))
                        {
                            writer.WriteLine(config.FormatRow(replacement));
                            seenUpsertIds.Add(id);
                        }
                        else
                        {
                            writer.WriteLine(line);
                        }
                    }
                }

                // Append any upserted Ids that were not already present in the file.
                foreach (KeyValuePair<int, T> kvp in upserts)
                {
                    if (!seenUpsertIds.Contains(kvp.Key))
                    {
                        writer.WriteLine(config.FormatRow(kvp.Value));
                    }
                }
            }

            File.Move(tempPath, path, overwrite: true);
        }

        /// <summary>
        /// Streams rows from the CSV file that match the specified predicate.
        /// Returns an empty sequence if the file does not exist.
        /// </summary>
        public IEnumerable<T> Where(string path, Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            if (!File.Exists(path))
                yield break;

            using var reader = new StreamReader(path, Encoding.UTF8);

            if (reader.ReadLine() is null)
                yield break;

            string? line;
            int lineNumber = 1;
            while ((line = reader.ReadLine()) is not null)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                T row;
                try
                {
                    row = ParseLine(line);
                }
                catch (Exception ex) 
                {
                    throw new Exception($"Line {lineNumber}: {ex.Message}", ex);
                }

                if (predicate(row))
                {
                    yield return row;
                }
            }
        }

        /// <summary>
        /// Returns the first row matching the predicate, or default if none match or the file does not exist.
        /// </summary>
        public T? FirstOrDefault(string path, Func<T, bool> predicate)
        {
            foreach (T row in Where(path, predicate))
            {
                return row;
            }

            return default;
        }

        /// <summary>
        /// Returns true if at least one row in the file matches the predicate.
        /// </summary>
        public bool Any(string path, Func<T, bool> predicate)
        {
            foreach (T _ in Where(path, predicate))
            {
                return true;
            }

            return false;
        }
    }
}
