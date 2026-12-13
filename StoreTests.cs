using CsvThree;

namespace UnitTestOne
{

    [TestClass]
    public sealed class StoreTests
    {
        private string tempDir = null!;

        [TestInitialize]
        public void Setup()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "CsvThreeTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }

        private string GetPath(string fileName) => Path.Combine(tempDir, fileName);

        [TestMethod]
        public void Load_MissingFile_ReturnsEmptyList()
        {
            string missingPath = GetPath("does_not_exist.csv");

            List<Student> rows = Student.Load(missingPath);

            Assert.IsNotNull(rows);
            Assert.AreEqual(0, rows.Count);
        }

        [TestMethod]
        public void SaveAndLoad_RoundTrip_PreservesRowsAndOrder()
        {
            string path = GetPath("students.csv");
            List<Student> seed =
            [
                new(1, "Arthur", "Pendelton", "(407) 555-0101"),
                new(2, "Jane", "Doe", "(407) 555-0102"),
                new(4, "Susan", "Bogger", "(814) 123-3174")
            ];

            Student.Save(path, seed);
            List<Student> loaded = Student.Load(path);

            Assert.AreEqual(3, loaded.Count);
            Assert.AreEqual(1, loaded[0].Id);
            Assert.AreEqual("Arthur", loaded[0].FirstName);
            Assert.AreEqual("(814) 123-3174", loaded[2].Phone);
        }

        [TestMethod]
        public void MergeById_DeletesUpdatesAndAppends_MatchesExpectedState()
        {
            string path = GetPath("parts.csv");
            List<Part> initial =
            [
                new(1, "BRK-01", "Brake Pad", 49.95m),
                new(2, "FLT-02", "Oil Filter", 12.50m),
                new(3, "SPK-03", "Spark Plug", 8.25m),
                new(4, "BELT-04", "Serpentine Belt", 31.00m)
            ];
            Part.Save(path, initial);

            // Delete ID 3, update IDs 1 & 2, and insert IDs 5 & 6.
            int[] deletedIds = [3];
            Dictionary<int, Part> upserts = new()
            {
                [1] = new(1, "BRK-01", "Brake Pad", 54.95m),
                [2] = new(2, "FLT-02", "Oil Filter", 14.00m),
                [5] = new(5, "ROT-05", "Brake Rotor", 78.50m),
                [6] = new(6, "ALT-06", "Alternator", 179.00m)
            };

            Part.MergeById(path, deletedIds, upserts);
            List<Part> result = Part.Load(path);

            Assert.AreEqual(5, result.Count);
            Assert.IsFalse(result.Any(p => p.Id == 3));
            Assert.AreEqual(54.95m, result.First(p => p.Id == 1).Price);
            Assert.AreEqual(14.00m, result.First(p => p.Id == 2).Price);
            Assert.AreEqual("ROT-05", result.First(p => p.Id == 5).Sku);
            Assert.AreEqual(179.00m, result.First(p => p.Id == 6).Price);
        }

        [TestMethod]
        public void DeleteById_RemovesTargetIdsAndKeepsHeader()
        {
            string path = GetPath("products.csv");
            Product.Save(path,
            [
                new(10, "KIT-A", "Tune-Up Kit", 89.00m, 15),
                new(20, "KIT-B", "Brake Service Kit", 129.50m, 8),
                new(30, "KIT-C", "Old Bundle", 45.00m, 3)
            ]);

            Product.DeleteById(path, [20, 999]); // 999 is a no-op
            List<Product> remaining = Product.Load(path);

            Assert.AreEqual(2, remaining.Count);
            CollectionAssert.AreEqual(new[] { 10, 30 }, remaining.Select(p => p.Id).ToArray());
        }

        [TestMethod]
        public void UtilClean_StripsBlockedDelimitersAndTrims()
        {
            string cleaned = Util.Clean("  \"Widget, A\"\t\r\n ");
            Assert.AreEqual("Widget A", cleaned);
        }

        [TestMethod]
        public void Load_WrongColumnCount_ThrowsFormatException()
        {
            string path = GetPath("bad_columns.csv");
            File.WriteAllLines(path,
            [
                Student.HeaderLine,
                "1,Only,ThreeCols"
            ]);

            Assert.ThrowsExactly<Exception>(() => Student.Load(path));
        }

        [TestMethod]
        public void ProgramScenario_StudentCrudAndMerge_UpdatesExpectedRows()
        {
            string filePath = GetPath("students.csv");

            List<Student> students =
            [
                new(1, "Arthur", "Pendelton", "(407) 555-0101"),
        new(2, "Jane", "Doe", "(407) 555-0102"),
        new(3, "Delete", "Me", "(407) 555-0103"),
        new(4, "Susan", "Bogger", "(814) 123-3174")
            ];

            Student.Save(filePath, students);
            students = Student.Load(filePath);

            students.Add(new Student(5, "Janice", "Chon", "(407) 226-4761"));
            students.Add(new Student(6, "Jackie", "Davis", "(407) 223-4331"));

            students.Find(x => x.Id == 5)!.Phone = "(407) 555-3333";
            students.Find(x => x.Id == 6)!.Phone = "(407) 444-7453";
            students.Find(x => x.Id == 2)!.Phone = "(407) 555-9999";

            List<int> deletedIds = [3];
            int removedCount = students.RemoveAll(x => x.Id == 3);
            Assert.AreEqual(1, removedCount);

            Dictionary<int, Student> upserts = students.ToDictionary(s => s.Id);
            Student.MergeById(filePath, deletedIds, upserts);

            List<Student> reloaded = Student.Load(filePath);
            Assert.AreEqual(5, reloaded.Count);
            Assert.IsFalse(reloaded.Any(s => s.Id == 3));
            Assert.AreEqual("(407) 555-9999", reloaded.First(s => s.Id == 2).Phone);
            Assert.AreEqual("(407) 555-3333", reloaded.First(s => s.Id == 5).Phone);
            Assert.AreEqual("(407) 444-7453", reloaded.First(s => s.Id == 6).Phone);
        }

        [TestMethod]
        public void ProgramScenario_PartTwoDeltaMerges_AppliesSequentialChanges()
        {
            string filePath = GetPath("parts.csv");

            List<Part> seedParts =
            [
                new(1, "BRK-01", "Brake Pad", 49.95m),
        new(2, "FLT-02", "Oil Filter", 12.50m),
        new(3, "SPK-03", "Spark Plug", 8.25m),
        new(4, "BELT-04", "Serpentine Belt", 31.00m)
            ];

            Part.Save(filePath, seedParts);

            // Merge #1
            Dictionary<int, Part> delta = new()
            {
                [1] = new(1, "BRK-01", "Brake Pad", 54.95m),
                [2] = new(2, "FLT-02", "Oil Filter", 14.00m),
                [5] = new(5, "ROT-05", "Brake Rotor", 78.50m),
                [6] = new(6, "ALT-06", "Alternator", 179.00m)
            };
            List<int> deletedIds = [3];

            Part.MergeById(filePath, deletedIds, delta);
            delta.Clear();
            deletedIds.Clear();

            // Merge #2
            deletedIds.Add(4);
            delta[5] = new(5, "ROT-05", "Brake Rotor", 74.00m);
            delta[7] = new(7, "STR-07", "Starter Motor", 142.00m);
            delta[8] = new(8, "WTR-08", "Water Pump", 64.25m);

            Part.MergeById(filePath, deletedIds, delta);

            List<Part> finalParts = Part.Load(filePath);
            Assert.AreEqual(6, finalParts.Count);
            CollectionAssert.AreEqual(new[] { 1, 2, 5, 6, 7, 8 }, finalParts.Select(p => p.Id).ToArray());
            Assert.AreEqual(74.00m, finalParts.First(p => p.Id == 5).Price);
            Assert.AreEqual(142.00m, finalParts.First(p => p.Id == 7).Price);
        }

        [TestMethod]
        public void ProgramScenario_ProductShuffledOps_PersistsExpectedState()
        {
            string filePath = GetPath("products.csv");

            List<Product> products =
            [
                new(10, "KIT-A", "Tune-Up Kit", 89.00m, 15),
        new(20, "KIT-B", "Brake Service Kit", 129.50m, 8),
        new(30, "KIT-C", "Old Bundle", 45.00m, 3),
        new(40, "KIT-D", "Fluid Pack", 24.75m, 40)
            ];

            Product.Save(filePath, products);
            products = Product.Load(filePath);

            products.Add(new Product(50, "KIT-E", "Wiper Set", 19.99m, 25));
            products.Add(new Product(60, "KIT-F", "Cabin Filter", 16.50m, 10));

            products.Find(p => p.Id == 60)!.StockQty = 18;

            Product kit10 = products.Find(p => p.Id == 10)!;
            kit10.StockQty = 12;
            kit10.Price = 92.00m;

            List<int> deletedIds = [30];
            int removedCount = products.RemoveAll(p => p.Id == 30);
            Assert.AreEqual(1, removedCount);

            Dictionary<int, Product> upserts = products.ToDictionary(p => p.Id);
            Product.MergeById(filePath, deletedIds, upserts);

            List<Product> reloaded = Product.Load(filePath);
            Assert.AreEqual(5, reloaded.Count);
            Assert.IsFalse(reloaded.Any(p => p.Id == 30));

            Product updated10 = reloaded.First(p => p.Id == 10);
            Assert.AreEqual(92.00m, updated10.Price);
            Assert.AreEqual(12, updated10.StockQty);
            Assert.AreEqual(18, reloaded.First(p => p.Id == 60).StockQty);
        }

        [TestMethod]
        public void PartScenario_SequentialDeltaMerges_UpdatesAndAppendsExpectedRows()
        {
            string filePath = GetPath("parts.csv");

            // 1. Seed file with initial rows.
            List<Part> seedParts =
            [
                new(1, "BRK-01", "Brake Pad", 49.95m),
        new(2, "FLT-02", "Oil Filter", 12.50m),
        new(3, "SPK-03", "Spark Plug", 8.25m),
        new(4, "BELT-04", "Serpentine Belt", 31.00m)
            ];

            Part.Save(filePath, seedParts);

            // 2. First delta batch: DELETE -> INSERT -> UPDATE, then Merge #1.
            Dictionary<int, Part> delta = new()
            {
                [1] = new(1, "BRK-01", "Brake Pad", 54.95m),
                [2] = new(2, "FLT-02", "Oil Filter", 14.00m),
                [5] = new(5, "ROT-05", "Brake Rotor", 78.50m),
                [6] = new(6, "ALT-06", "Alternator", 179.00m)
            };

            List<int> deletedIds = [3];
            Part.MergeById(filePath, deletedIds, delta);
            delta.Clear();
            deletedIds.Clear();

            // 3. Second delta batch: new rows, an update to an existing row, and a delete, then Merge #2.
            deletedIds.Add(4);
            delta[5] = new(5, "ROT-05", "Brake Rotor", 74.00m);
            delta[7] = new(7, "STR-07", "Starter Motor", 142.00m);
            delta[8] = new(8, "WTR-08", "Water Pump", 64.25m);

            Part.MergeById(filePath, deletedIds, delta);
            delta.Clear();
            deletedIds.Clear();

            // 4. Reload and verify file contents.
            List<Part> finalParts = Part.Load(filePath);
            Assert.AreEqual(6, finalParts.Count);
            CollectionAssert.AreEqual(new[] { 1, 2, 5, 6, 7, 8 }, finalParts.Select(p => p.Id).ToArray());
            Assert.AreEqual(74.00m, finalParts.First(p => p.Id == 5).Price);
            Assert.AreEqual(142.00m, finalParts.First(p => p.Id == 7).Price);
            Assert.AreEqual(64.25m, finalParts.First(p => p.Id == 8).Price);
        }

        [TestMethod]
        public void ProductScenario_ShuffledCrudOps_PersistsExpectedRows()
        {
            string filePath = GetPath("products.csv");

            // 1. Write sample data to file.
            List<Product> products =
            [
                new(10, "KIT-A", "Tune-Up Kit", 89.00m, 15),
        new(20, "KIT-B", "Brake Service Kit", 129.50m, 8),
        new(30, "KIT-C", "Old Bundle", 45.00m, 3),
        new(40, "KIT-D", "Fluid Pack", 24.75m, 40)
            ];

            Product.Save(filePath, products);

            // 2. Load and run operations in a shuffled order: INSERT -> UPDATE -> DELETE.
            products = Product.Load(filePath);

            products.Add(new Product(50, "KIT-E", "Wiper Set", 19.99m, 25));
            products.Add(new Product(60, "KIT-F", "Cabin Filter", 16.50m, 10));

            int filterIdx = products.FindIndex(p => p.Id == 60);
            if (filterIdx >= 0)
            {
                products[filterIdx].StockQty = 18;
            }

            int kitIdx = products.FindIndex(p => p.Id == 10);
            if (kitIdx >= 0)
            {
                products[kitIdx].StockQty = 12;
                products[kitIdx].Price = 92.00m;
            }

            List<int> deletedIds = [30];
            int removedCount = products.RemoveAll(p => p.Id == 30);
            Assert.AreEqual(1, removedCount);

            // 3. Merge changes into file.
            Dictionary<int, Product> upserts = products.ToDictionary(p => p.Id);
            Product.MergeById(filePath, deletedIds, upserts);

            // 4. Reload and verify file contents.
            products = Product.Load(filePath);
            Assert.AreEqual(5, products.Count);
            Assert.IsFalse(products.Any(p => p.Id == 30));

            Product updated10 = products.First(p => p.Id == 10);
            Assert.AreEqual(92.00m, updated10.Price);
            Assert.AreEqual(12, updated10.StockQty);

            Product updated60 = products.First(p => p.Id == 60);
            Assert.AreEqual(18, updated60.StockQty);
        }

        [TestMethod]
        public void RoundTrip_SaveLoadMergeAndResave_PreservesAllFieldsAndSanitizedValues()
        {
            string firstPath = GetPath("roundtrip_first.csv");
            string secondPath = GetPath("roundtrip_second.csv");

            List<Product> initial =
            [
                new(100, "  SKU-100  ", "Widget, \"Deluxe\"\t\r\n", 19.95m, 25),
        new(101, "SKU-101", "Gasket Kit", 7.50m, 120),
        new(102, "SKU-102", "Obsolete Part", 3.25m, 0)
            ];

            // 1. Save -> Load round-trip (including blocked characters sanitized by Util.Clean).
            Product.Save(firstPath, initial);
            List<Product> loaded = Product.Load(firstPath);

            Assert.AreEqual(3, loaded.Count);
            Assert.AreEqual(100, loaded[0].Id);
            Assert.AreEqual("SKU-100", loaded[0].Code);
            Assert.AreEqual("Widget Deluxe", loaded[0].Description);
            Assert.AreEqual(19.95m, loaded[0].Price);
            Assert.AreEqual(25, loaded[0].StockQty);

            // 2. Apply delete + update + insert via MergeById, then reload.
            int[] deletedIds = [102];
            Dictionary<int, Product> upserts = new()
            {
                [100] = new(100, "SKU-100", "Widget Deluxe", 21.50m, 30),
                [103] = new(103, "SKU-103", "Bearing Seal", 14.00m, 50)
            };

            Product.MergeById(firstPath, deletedIds, upserts);
            List<Product> afterMerge = Product.Load(firstPath);

            // 3. Save merged rows to a second file and reload to verify idempotent round-trip.
            Product.Save(secondPath, afterMerge);
            List<Product> roundTrippedAgain = Product.Load(secondPath);

            Assert.AreEqual(3, roundTrippedAgain.Count);
            CollectionAssert.AreEqual(
                new[] { 100, 101, 103 },
                roundTrippedAgain.Select(p => p.Id).ToArray()
            );

            Product row100 = roundTrippedAgain.First(p => p.Id == 100);
            Assert.AreEqual("SKU-100", row100.Code);
            Assert.AreEqual("Widget Deluxe", row100.Description);
            Assert.AreEqual(21.50m, row100.Price);
            Assert.AreEqual(30, row100.StockQty);

            Product row101 = roundTrippedAgain.First(p => p.Id == 101);
            Assert.AreEqual("SKU-101", row101.Code);
            Assert.AreEqual("Gasket Kit", row101.Description);
            Assert.AreEqual(7.50m, row101.Price);
            Assert.AreEqual(120, row101.StockQty);

            Product row103 = roundTrippedAgain.First(p => p.Id == 103);
            Assert.AreEqual("SKU-103", row103.Code);
            Assert.AreEqual("Bearing Seal", row103.Description);
            Assert.AreEqual(14.00m, row103.Price);
            Assert.AreEqual(50, row103.StockQty);
        }
    }
}
