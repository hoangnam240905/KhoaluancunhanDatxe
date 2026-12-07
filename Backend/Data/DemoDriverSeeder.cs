using Backend.Constants;
using Backend.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Backend.Data;

/// <summary>
/// Demo fleet staffing (council review 2026-12-05): the demo database holds more drivers than cars, so every
/// with-driver booking can be staffed. Tops the active drivers up to <c>target</c> (260 for 250 + 7 cars) with
/// generated, already verified drivers; safe to run on every start — existing drivers are never changed and a
/// generated driver is recognised by its e-mail, so nothing is created twice.
/// Licence mix over all active drivers: B group (B, old B2/B1) 235 · C group (C, C1, old C) 15 · D1 or higher 10.
/// Each new driver gets a unique 12-digit licence number; PersonLicenseBackfill then copies it into PersonLicenses.
/// </summary>
public static class DemoDriverSeeder
{
    public const int DefaultTarget = 260;
    public const string EmailDomain = "drivex.demo";
    public const string EmailPrefix = "taixe";

    private static readonly string[] Surnames =
        ["Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Vũ", "Võ", "Đặng", "Bùi", "Đỗ", "Hồ", "Ngô", "Dương", "Lý"];
    private static readonly string[] Middles = ["Văn", "Minh", "Quốc", "Thanh", "Hữu", "Đức", "Công", "Thị", "Ngọc", "Hoàng"];
    private static readonly string[] Givens =
        ["An", "Bình", "Cường", "Dũng", "Duy", "Giang", "Hải", "Hiếu", "Hòa", "Hùng", "Huy", "Khang", "Khoa", "Lâm", "Long",
         "Nam", "Nhân", "Phát", "Phong", "Phúc", "Quân", "Sơn", "Tài", "Tâm", "Thắng", "Thịnh", "Tiến", "Toàn", "Trung", "Tuấn", "Việt", "Vinh"];

    public sealed record Result(int Created, int ActiveDrivers, int GroupB, int GroupC, int GroupD);

    public static Result EnsureDrivers(CarRentalDbContext db, int target = DefaultTarget, ILogger? logger = null)
    {
        var driverRole = db.Roles.AsNoTracking().FirstOrDefault(r => r.RoleName == RoleNames.Driver);
        if (driverRole is null)
            return new Result(0, 0, 0, 0, 0);

        var active = db.Drivers.AsNoTracking().Where(d => d.IsActive).Select(d => d.LicenseClass).ToList();
        int b = active.Count(c => Group(c) == 'B'), c = active.Count(cl => Group(cl) == 'C'), d = active.Count(cl => Group(cl) == 'D');
        var missing = target - active.Count;
        if (missing <= 0)
            return new Result(0, active.Count, b, c, d);

        // Fill each licence group up to its share of the target, B last so it takes the remainder.
        var needD = Math.Max(0, 10 - d);
        var needC = Math.Max(0, 15 - c);
        needD = Math.Min(needD, missing);
        needC = Math.Min(needC, missing - needD);
        var classes = Enumerable.Repeat("D1", needD)
            .Concat(Enumerable.Repeat("C", needC))
            .Concat(Enumerable.Repeat("B", missing - needD - needC))
            .ToList();

        var emails = db.Users.AsNoTracking().Select(u => u.Email.ToLower()).ToHashSet();
        var phones = db.Users.AsNoTracking().Select(u => u.Phone).ToHashSet();
        var numbers = db.Drivers.AsNoTracking().Select(x => x.LicenseNumber)
            .Concat(db.Customers.AsNoTracking().Where(x => x.DriverLicenseNumber != null).Select(x => x.DriverLicenseNumber!))
            .Concat(db.PersonLicenses.AsNoTracking().Select(x => x.Number))
            .ToHashSet();

        var now = DateTime.UtcNow;
        var created = 0;
        var seq = 0;
        foreach (var licenceClass in classes)
        {
            string email, phone, number;
            do
            {
                seq++;
                email = $"{EmailPrefix}{seq:D3}@{EmailDomain}";
                phone = $"0968{seq:D6}";
                number = $"79{8000000000L + seq:D10}";
            } while (emails.Contains(email) || phones.Contains(phone) || numbers.Contains(number));
            emails.Add(email); phones.Add(phone); numbers.Add(number);

            var user = new User
            {
                Email = email,
                PasswordHash = DbSeeder.SeedPasswordHash,
                FullName = $"{Surnames[seq % Surnames.Length]} {Middles[(seq / 3) % Middles.Length]} {Givens[(seq * 7) % Givens.Length]}",
                Phone = phone,
                RoleId = driverRole.RoleId,
                IsActive = true,
                IsEmailVerified = true,
                CreatedAt = now
            };
            db.Users.Add(user);
            db.SaveChanges();

            db.Drivers.Add(new Driver
            {
                DriverId = user.UserId,
                LicenseNumber = number,
                LicenseClass = licenceClass,
                LicenseIssueDate = new DateOnly(2018 + seq % 6, 1 + seq % 12, 1 + seq % 27),
                LicenseExpiry = new DateOnly(2031 + seq % 5, 1 + seq % 12, 1 + seq % 27),
                Status = DriverStatuses.Available,
                IsActive = true,
                AverageRating = 4.0m + (seq % 10) / 10m,
                TotalTrips = seq % 150,
                ExperienceYears = 2 + seq % 15,
                VerificationStatus = DriverVerificationStatuses.Verified,
                VerifiedByName = "Dữ liệu demo",
                VerifiedAt = now
            });
            created++;
        }
        db.SaveChanges();

        var final = db.Drivers.AsNoTracking().Where(x => x.IsActive).Select(x => x.LicenseClass).ToList();
        var result = new Result(created, final.Count,
            final.Count(cl => Group(cl) == 'B'), final.Count(cl => Group(cl) == 'C'), final.Count(cl => Group(cl) == 'D'));
        logger?.LogInformation(
            "Demo drivers: created {Created}, active {Active} (B {B} · C {C} · D1+ {D}).",
            result.Created, result.ActiveDrivers, result.GroupB, result.GroupC, result.GroupD);
        return result;
    }

    private static char Group(string? licenceClass) => licenceClass switch
    {
        "C" or "C1" or "C-cu" => 'C',
        "D1" or "D2" or "D" or "D-cu" or "E-cu" => 'D',
        _ => 'B'
    };
}
