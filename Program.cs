namespace CsvThree
{
    internal class Program
    {
        static void Main(string[] args)
        {
            TestStudent();
            Console.WriteLine();
        }


        static void TestStudent()
        {
            const string filePath = "students.csv";

            // 1. Write Sample Data to file.
            List<Student> students =
            [
                new(1, "Arthur", "Pendelton", "(407) 555-0101"),
                new(2, "Jane", "Doe", "(407) 555-0102"),
                new(3, "Delete", "Me", "(407) 555-0103"),
                new(4, "Susan", "Bogger", "(814) 123-3174")
            ];

            Student.Save(filePath, students);
            students.Clear();
            students = Student.Load(filePath);

            // 2. CRUD operations.

            // INSERT
            students.Add(new Student(5, "Janice", "Chon", "(407) 226-4761"));
            students.Add(new Student(6, "Jackie", "Davis", "(407) 223-4331"));

            // UPDATE
            int i = students.FindIndex(x => x.Id == 5);
            if (i >= 0)
            {
                students[i].Phone = "(407) 555-3333";
            }

            int j = students.FindIndex(x => x.Id == 6);
            if (j >= 0)
            {
                students[j].Phone = "(407) 444-7453";
            }

            // UPDATE existing row from file
            int k = students.FindIndex(x => x.Id == 2);
            if (k >= 0)
            {
                students[k].Phone = "(407) 555-9999";
            }

            // DELETE
            List<int> deletedIds = new();
            int removedCount = students.RemoveAll(x => x.Id == 3);
            deletedIds.Add(3);

            Console.WriteLine($"Deleted {removedCount} row(s) with ID 3.");

            // 4. Merge new data into file.
            Dictionary<int, Student> b = students.ToDictionary(s => s.Id);
            Student.MergeById(filePath, deletedIds, b);
            Console.WriteLine($"Saved {students.Count} Student(s) to {filePath}.");

            // 5. Print file to console.
            students.Clear();
            students = Student.Load(filePath);
            foreach (Student st in students)
            {
                Console.WriteLine(Student.Format(st));
            }
            Console.WriteLine();

            // 6. Query matching rows with Where.
            IEnumerable<Student> areaCode407 = Student.Where(filePath, s => s.Phone.StartsWith("(407)"));
            Console.WriteLine("Students with (407) phone:");
            foreach (Student st in areaCode407)
            {
                Console.WriteLine($"{Student.Format(st)}");
            }
        }

    }
}
