using Backend.Constants;
using Backend.Entities;

namespace Backend.Data;

public static class DbSeeder
{
    internal const string DefaultPasswordHash = "$2a$11$3m3UqMzFHr5xfsLvPE47R.4tD/uIDb7SMZ/hTQFl1ZrGUl9zUdN.a";

    /// <summary>
    /// Hash given to accounts the seeders create. Default = "Password123!" (local + tests). A public host sets
    /// Seed:DemoPassword so the demo accounts of a fresh database do not use the password published in the repo.
    /// </summary>
    internal static string SeedPasswordHash { get; set; } = DefaultPasswordHash;

    public static void Seed(CarRentalDbContext db)
    {
        if (db.Roles.Any()) return;

        db.Roles.AddRange(
            new Role { RoleName = RoleNames.Admin, Description = "Quản trị hệ thống" },
            new Role { RoleName = RoleNames.Dispatcher, Description = "Điều phối chuyến đi" },
            new Role { RoleName = RoleNames.Customer, Description = "Khách hàng thuê xe" },
            new Role { RoleName = RoleNames.Driver, Description = "Tài xế" });
        db.SaveChanges();

        var now = DateTime.UtcNow;

        db.Users.AddRange(
            new User { Email = "admin@carrental.vn", PasswordHash = SeedPasswordHash, FullName = "Nguyễn Văn Admin", Phone = "0901000001", RoleId = 1, CreatedAt = now },
            new User { Email = "dispatcher@carrental.vn", PasswordHash = SeedPasswordHash, FullName = "Trần Thị Điều Phối", Phone = "0901000002", RoleId = 2, CreatedAt = now },
            new User { Email = "customer1@gmail.com", PasswordHash = SeedPasswordHash, FullName = "Lê Văn Khách", Phone = "0912000001", RoleId = 3, CreatedAt = now },
            new User { Email = "customer2@gmail.com", PasswordHash = SeedPasswordHash, FullName = "Phạm Thị Mai", Phone = "0912000002", RoleId = 3, CreatedAt = now },
            new User { Email = "driver1@carrental.vn", PasswordHash = SeedPasswordHash, FullName = "Hoàng Văn Tài", Phone = "0923000001", RoleId = 4, CreatedAt = now },
            new User { Email = "driver2@carrental.vn", PasswordHash = SeedPasswordHash, FullName = "Võ Thị Lái", Phone = "0923000002", RoleId = 4, CreatedAt = now },
            new User { Email = "driver3@carrental.vn", PasswordHash = SeedPasswordHash, FullName = "Đặng Quốc Hùng", Phone = "0923000003", RoleId = 4, CreatedAt = now });
        db.SaveChanges();

        db.Customers.AddRange(
            // Sample self-drive customers already hold an approved class B licence (plan1.md Phần E).
            new Customer { CustomerId = 3, Address = "123 Nguyen Hue, Q1, TP.HCM", IdNumber = "079123456789", DateOfBirth = new DateOnly(1995, 3, 15), DriverLicenseNumber = "790300000003", DriverLicenseClass = "B", DriverLicenseExpiry = new DateOnly(2034, 12, 31), LicenseStatus = CustomerLicenseStatuses.Approved },
            new Customer { CustomerId = 4, Address = "456 Le Loi, Q3, TP.HCM", IdNumber = "079987654321", DateOfBirth = new DateOnly(1990, 8, 22), DriverLicenseNumber = "790400000004", DriverLicenseClass = "B", DriverLicenseExpiry = new DateOnly(2034, 12, 31), LicenseStatus = CustomerLicenseStatuses.Approved });

        db.Drivers.AddRange(
            // Sample drivers are already verified (plan1.md Phần D): old B2 licences cover cars up to 9 seats,
            // driver 7 holds D1 (16-seat van).
            new Driver { DriverId = 5, LicenseNumber = "B2-123456789", LicenseClass = "B2", LicenseExpiry = new DateOnly(2028, 12, 31), Status = DriverStatuses.Available, AverageRating = 4.80m, TotalTrips = 120, VerificationStatus = DriverVerificationStatuses.Verified },
            new Driver { DriverId = 6, LicenseNumber = "B2-987654321", LicenseClass = "B2", LicenseExpiry = new DateOnly(2027, 6, 30), Status = DriverStatuses.Available, AverageRating = 4.50m, TotalTrips = 85, VerificationStatus = DriverVerificationStatuses.Verified },
            new Driver { DriverId = 7, LicenseNumber = "790555666777", LicenseClass = "D1", LicenseExpiry = new DateOnly(2029, 1, 15), Status = DriverStatuses.Offline, AverageRating = 4.90m, TotalTrips = 200, VerificationStatus = DriverVerificationStatuses.Verified });
        db.SaveChanges();

        db.VehicleTypes.AddRange(
            new VehicleType
            {
                TypeName = "4 chỗ - Sedan", SeatCapacity = 4, MinLicenseClass = "B", PricePerDay = 800000, PricePerKm = 12000,
                DriverFeePerDay = PricingDefaults.DriverFeePerDay(800000),
                SelfDrivePricePerDay = 800000, SelfDriveIncludedKmPerDay = PricingDefaults.IncludedKmPerDay,
                SelfDriveExtraKmPrice = 12000,
                WithDriverDepositAmount = PricingDefaults.WithDriverDeposit(800000),
                SelfDriveDepositAmount = PricingDefaults.SelfDriveDeposit(800000),
                Description = "Xe sedan 4 chỗ, phù hợp đi nội thành"
            },
            new VehicleType
            {
                TypeName = "7 chỗ - SUV", SeatCapacity = 7, MinLicenseClass = "B", PricePerDay = 1200000, PricePerKm = 15000,
                DriverFeePerDay = PricingDefaults.DriverFeePerDay(1200000),
                SelfDrivePricePerDay = 1200000, SelfDriveIncludedKmPerDay = PricingDefaults.IncludedKmPerDay,
                SelfDriveExtraKmPrice = 15000,
                WithDriverDepositAmount = PricingDefaults.WithDriverDeposit(1200000),
                SelfDriveDepositAmount = PricingDefaults.SelfDriveDeposit(1200000),
                Description = "SUV 7 chỗ, phù hợp gia đình"
            },
            new VehicleType
            {
                TypeName = "16 chỗ - Van", SeatCapacity = 16, MinLicenseClass = "D1", PricePerDay = 2500000, PricePerKm = 20000,
                DriverFeePerDay = PricingDefaults.DriverFeePerDay(2500000),
                SelfDrivePricePerDay = 2500000, SelfDriveIncludedKmPerDay = PricingDefaults.IncludedKmPerDay,
                SelfDriveExtraKmPrice = 20000,
                WithDriverDepositAmount = PricingDefaults.WithDriverDeposit(2500000),
                SelfDriveDepositAmount = PricingDefaults.SelfDriveDeposit(2500000),
                Description = "Xe van 16 chỗ, phù hợp tour nhóm"
            },
            new VehicleType
            {
                TypeName = "Limousine 9 chỗ", SeatCapacity = 9, MinLicenseClass = "B", PricePerDay = 3500000, PricePerKm = 25000,
                DriverFeePerDay = PricingDefaults.DriverFeePerDay(3500000),
                SelfDrivePricePerDay = 3500000, SelfDriveIncludedKmPerDay = PricingDefaults.IncludedKmPerDay,
                SelfDriveExtraKmPrice = 25000,
                WithDriverDepositAmount = PricingDefaults.WithDriverDeposit(3500000),
                SelfDriveDepositAmount = PricingDefaults.SelfDriveDeposit(3500000),
                Description = "Xe limousine cao cấp"
            });
        db.SaveChanges();

        db.Vehicles.AddRange(
            new Vehicle { TypeId = 1, LicensePlate = "51A-12345", Brand = "Toyota", Model = "Vios", Year = 2022, Color = "Trắng", Status = VehicleStatuses.Available, CurrentKm = 45000, CreatedAt = now },
            new Vehicle { TypeId = 1, LicensePlate = "51B-67890", Brand = "Hyundai", Model = "Accent", Year = 2023, Color = "Bạc", Status = VehicleStatuses.Available, CurrentKm = 22000, CreatedAt = now },
            new Vehicle { TypeId = 2, LicensePlate = "51C-11111", Brand = "Toyota", Model = "Fortuner", Year = 2021, Color = "Đen", Status = VehicleStatuses.Available, CurrentKm = 78000, CreatedAt = now },
            new Vehicle { TypeId = 2, LicensePlate = "51D-22222", Brand = "Ford", Model = "Everest", Year = 2022, Color = "Xám", Status = VehicleStatuses.Available, CurrentKm = 55000, CreatedAt = now },
            new Vehicle { TypeId = 3, LicensePlate = "51E-33333", Brand = "Hyundai", Model = "Solati", Year = 2020, Color = "Trắng", Status = VehicleStatuses.Available, CurrentKm = 95000, CreatedAt = now },
            new Vehicle { TypeId = 4, LicensePlate = "51F-44444", Brand = "Ford", Model = "Transit", Year = 2023, Color = "Đen", Status = VehicleStatuses.Maintenance, CurrentKm = 12000, CreatedAt = now });
        db.SaveChanges();

        var servicedAt = now.AddDays(-10);
        foreach (var vehicle in db.Vehicles.OrderBy(v => v.VehicleId).ToList())
        {
            db.MaintenanceRecords.Add(new MaintenanceRecord
            {
                VehicleId = vehicle.VehicleId,
                MaintenanceType = MaintenanceTypes.Scheduled,
                ScheduledDate = servicedAt,
                CompletedDate = servicedAt,
                OdometerAtMaintenance = vehicle.CurrentKm,
                Notes = "Bảo trì định kỳ",
                CreatedAt = now
            });
        }
        db.SaveChanges();

        db.Bookings.AddRange(
            new Booking
            {
                CustomerId = 3, VehicleTypeId = 2,
                PickupAddress = "Sân bay Tân Sơn Nhất, TP.HCM",
                DropoffAddress = "Đà Lạt, Lâm Đồng",
                StartDate = new DateTime(2026, 9, 1, 8, 0, 0),
                EndDate = new DateTime(2026, 9, 3, 18, 0, 0),
                EstimatedDistance = 300, TotalAmount = 6600000,
                Status = BookingStatuses.Pending, Notes = "Thuê xe đi du lịch Đà Lạt 3 ngày", CreatedAt = now
            },
            new Booking
            {
                CustomerId = 4, VehicleTypeId = 1,
                PickupAddress = "123 Nguyen Hue, Q1, TP.HCM",
                DropoffAddress = "Vũng Tàu, Bà Rịa-Vũng Tàu",
                StartDate = new DateTime(2026, 8, 25, 6, 0, 0),
                EndDate = new DateTime(2026, 8, 25, 22, 0, 0),
                EstimatedDistance = 120, TotalAmount = 2240000,
                Status = BookingStatuses.Assigned, Notes = "Đi Vũng Tàu trong ngày", CreatedAt = now
            });
        db.SaveChanges();

        db.TripAssignments.Add(new TripAssignment
        {
            BookingId = 2, DriverId = 5, VehicleId = 1, AssignedBy = 2,
            AssignedAt = now, Status = TripAssignmentStatuses.Assigned
        });

        var assignedDriver = db.Drivers.Find(5);
        if (assignedDriver is not null)
            assignedDriver.Status = DriverStatuses.Busy;
        var assignedVehicle = db.Vehicles.Find(1);
        if (assignedVehicle is not null)
            assignedVehicle.Status = VehicleStatuses.Rented;

        db.BookingStatusHistories.AddRange(
            new BookingStatusHistory { BookingId = 1, NewStatus = BookingStatuses.Pending, ChangedBy = 3, Note = "Khách tạo đơn đặt xe", ChangedAt = now },
            new BookingStatusHistory { BookingId = 2, NewStatus = BookingStatuses.Pending, ChangedBy = 4, Note = "Khách tạo đơn đặt xe", ChangedAt = now },
            new BookingStatusHistory { BookingId = 2, OldStatus = BookingStatuses.Pending, NewStatus = BookingStatuses.Confirmed, ChangedBy = 2, Note = "Điều phối xác nhận đơn", ChangedAt = now },
            new BookingStatusHistory { BookingId = 2, OldStatus = BookingStatuses.Confirmed, NewStatus = BookingStatuses.Assigned, ChangedBy = 2, Note = "Phân công tài xế Hoàng Văn Tài", ChangedAt = now });

        db.Payments.Add(new Payment
        {
            BookingId = 2, Amount = 2240000, Method = "BankTransfer", Status = "Paid",
            TransactionRef = "TXN-20260825-001", PaidAt = new DateTime(2026, 8, 24, 15, 30, 0), CreatedAt = now
        });

        db.SaveChanges();
    }
}
