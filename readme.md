# CsvThree

**CsvThree** is a lightweight C# (.NET 10.0) library and console application for performing strongly-typed CRUD (Create, Read, Update, Delete) and LINQ-style queries directly on CSV files. It provides atomic file writes, ID-based merging/upserting and clean Active Record-style static helpers for domain models.

## Features

- **Generic CSV Storage Engine (`CsvStore<T>`):** Handles file I/O and UTF-8 encoding.
- **Atomic File Writes:** All write operations (`Save`, `DeleteById`, `UpsertById`, `MergeById`) stream changes to a temporary file first before atomically replacing the target file via `File.Move`, preventing file corruption.
- **ID-Based Operations:** Supports targeted row deletions (`DeleteById`), in-place updates and appends (`UpsertById`), and combined sync operations (`MergeById`).
- **Lazy Streaming Queries:** Query large CSV files with low memory overhead using `Where`, `FirstOrDefault`, and `Any` without loading the entire dataset into memory.

## Usage Examples

### Basic CRUD & Merging
Models like `Student`, `Product`, and `Part` expose static helper methods so you can interact with CSV files.

```csharp
using CsvThree;

string path = "students.csv";

// 1. Save records to disk.
var students = new List<Student>
{
    new(1, "Arthur", "Pendelton", "(407) 555-0101"),
    new(2, "Jane", "Doe", "(407) 555-0102"),
    new(3, "Delete", "Me", "(407) 555-0103")
};
Student.Save(path, students);

// 2. Load records from disk.
List<Student> loaded = Student.Load(path);

// 3. Batch Delete and Upsert (Merge).
var deletedIds = new[] { 3 };
var upserts = new Dictionary<int, Student>
{
    [2] = new(2, "Jane", "Doe", "(407) 555-9999"),   // Updates existing ID 2
    [4] = new(4, "Janice", "Chon", "(407) 226-4761") // Appends new ID 4
};

Student.MergeById(path, deletedIds, upserts);
```

### Streaming Queries
Use `Where`, `FirstOrDefault`, or `Any` to read from disk and filter rows:

```csharp
// Stream all students with a (407) area code.
List<Student> localStudents = Student.Where("students.csv", s => s.Phone.StartsWith("(407)"));

// Find a product by code.
Product? item = Product.FirstOrDefault("products.csv", p => p.Code == "WIDGET-01");

// Are any parts over $100?
bool hasExpensiveParts = Part.Any("parts.csv", p => p.Price > 100m);
```

