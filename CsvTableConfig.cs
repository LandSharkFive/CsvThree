namespace CsvThree
{
    public sealed class CsvTableConfig<T>
    {
        // Header line written at the top of the CSV file.
        public required string HeaderLine { get; init; }

        // Expected number of comma-separated fields per data row.
        public required int ColumnCount { get; init; }

        // Extracts the primary integer Id from a row instance.
        public required Func<T, int> GetId { get; init; }

        // Converts parsed and cleaned CSV fields into an instance of T.
        public required Func<string[], T> FromFields { get; init; }

        // Formats an instance of T into a CSV data line.
        public required Func<T, string> FormatRow { get; init; }
    }
}
