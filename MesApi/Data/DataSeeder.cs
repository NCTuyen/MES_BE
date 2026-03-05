using MesApi.Models;

namespace MesApi.Data
{
    public static class DataSeeder
    {
        public static async Task SeedAsync(MesDbContext db)
        {
            // ===== SEED PRODUCT =====
            if (!db.Products.Any())
            {
                var products = new List<Product>
                {
                    new Product
                    {
                        ProductCode = "P001",
                        ProductName = "Motor Housing",
                        Category = "Mechanical",
                        Unit = "PCS",
                        StandardCycleTime = 45,
                        Description = "Main motor body frame"
                    },
                    new Product
                    {
                        ProductCode = "P002",
                        ProductName = "Control Board",
                        Category = "Electronics",
                        Unit = "PCS",
                        StandardCycleTime = 30,
                        Description = "PCB assembly"
                    },
                    new Product
                    {
                        ProductCode = "P003",
                        ProductName = "Gear Assembly",
                        Category = "Mechanical",
                        Unit = "PCS",
                        StandardCycleTime = 60,
                        Description = "Gearbox module"
                    }
                };

                db.Products.AddRange(products);
                await db.SaveChangesAsync();
            }

            // ===== SEED LINE =====
            if (!db.Lines.Any())
            {
                var lines = new List<Line>
                {
                    new Line
                    {
                        LineCode = "L01",
                        LineName = "Assembly Line 1",
                        Location = "Workshop A",
                        Status = "Active"
                    },
                    new Line
                    {
                        LineCode = "L02",
                        LineName = "Assembly Line 2",
                        Location = "Workshop A",
                        Status = "Active"
                    },
                    new Line
                    {
                        LineCode = "L03",
                        LineName = "Electronics Line",
                        Location = "Workshop B",
                        Status = "Maintenance"
                    }
                };

                db.Lines.AddRange(lines);
                await db.SaveChangesAsync();
            }

            // ===== SEED SHIFT =====
            if (!db.Shifts.Any())
            {
                var shifts = new List<Shift>
                {
                    new Shift
                    {
                        ShiftCode = "S1",
                        ShiftName = "Morning Shift",
                        StartTime = new TimeOnly(6, 0),
                        EndTime = new TimeOnly(14, 0),
                        IsOvernight = false
                    },
                    new Shift
                    {
                        ShiftCode = "S2",
                        ShiftName = "Afternoon Shift",
                        StartTime = new TimeOnly(14, 0),
                        EndTime = new TimeOnly(22, 0),
                        IsOvernight = false
                    },
                    new Shift
                    {
                        ShiftCode = "S3",
                        ShiftName = "Night Shift",
                        StartTime = new TimeOnly(22, 0),
                        EndTime = new TimeOnly(6, 0),
                        IsOvernight = true
                    }
                };

                db.Shifts.AddRange(shifts);
                await db.SaveChangesAsync();
            }
        }
    }
}