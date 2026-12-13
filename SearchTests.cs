using CsvThree;

namespace UnitTestOne
{

    [TestClass]
    public sealed class SearchTests
    {
        [TestClass]
        public sealed class ProductQueryTests
        {
            private static string GetTempCsvPath() =>
                Path.Combine(Path.GetTempPath(), $"csvthree_products_{Guid.NewGuid():N}.csv");

            private static void CleanupFile(string path)
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }

            /// <summary>Verifies Where streams rows matching compound field conditions.</summary>
            [TestMethod]
            public void Where_MatchingCondition_ReturnsExpectedProducts()
            {
                string path = GetTempCsvPath();
                try
                {
                    Product.Save(path,
                    [
                        new(10, "KIT-A", "Tune-Up Kit", 89.00m, 15),
                        new(20, "KIT-B", "Brake Service Kit", 129.50m, 8),
                        new(30, "KIT-C", "Old Bundle", 45.00m, 3),
                        new(40, "KIT-D", "Fluid Pack", 24.75m, 40)
                    ]);

                    List<Product> matches = Product
                        .Where(path, p => p.StockQty < 10 && p.Price >= 50m)
                        .ToList();

                    Assert.AreEqual(1, matches.Count);
                    Assert.AreEqual(20, matches[0].Id);
                    Assert.AreEqual("KIT-B", matches[0].Code);
                }
                finally
                {
                    CleanupFile(path);
                }
            }

            /// <summary>Verifies Any returns true when a match exists and false when none match.</summary>
            [TestMethod]
            public void Any_PredicateMatchesOrDoesNotMatch_ReturnsExpectedBoolean()
            {
                string path = GetTempCsvPath();
                try
                {
                    Product.Save(path,
                    [
                        new(10, "KIT-A", "Tune-Up Kit", 89.00m, 15),
                        new(20, "KIT-B", "Brake Service Kit", 129.50m, 8),
                        new(40, "KIT-D", "Fluid Pack", 24.75m, 40)
                    ]);

                    bool hasLowStock = Product.Any(path, p => p.StockQty < 10);
                    bool hasOverpriced = Product.Any(path, p => p.Price > 500m);

                    Assert.IsTrue(hasLowStock);
                    Assert.IsFalse(hasOverpriced);
                }
                finally
                {
                    CleanupFile(path);
                }
            }

            /// <summary>Verifies FirstOrDefault returns the first matching product or null when none match.</summary>
            [TestMethod]
            public void FirstOrDefault_MatchingAndNonMatchingPredicates_ReturnsExpectedProduct()
            {
                string path = GetTempCsvPath();
                try
                {
                    Product.Save(path,
                    [
                        new(10, "KIT-A", "Tune-Up Kit", 89.00m, 15),
                        new(20, "KIT-B", "Brake Service Kit", 129.50m, 8),
                        new(30, "KIT-C", "Old Bundle", 45.00m, 3),
                        new(40, "KIT-D", "Fluid Pack", 24.75m, 40)
                    ]);

                    Product? match = Product.FirstOrDefault(path, p => p.Price < 100m);
                    Product? missing = Product.FirstOrDefault(path, p => p.Code == "NON-EXISTENT");

                    Assert.IsNotNull(match);
                    Assert.AreEqual(10, match.Id);
                    Assert.AreEqual("KIT-A", match.Code);
                    Assert.IsNull(missing);
                }
                finally
                {
                    CleanupFile(path);
                }
            }
        }
    }
}
