using ApexPost.Application.Interfaces;
using ApexPost.Domain.Entities;
using ApexPost.Domain.Enums;
using ApexPost.Domain.ValueObjects;
using ApexPost.Infrastructure.Services;

namespace ApexPost.Testing.Api;

/// <summary>
/// Week 6: fictional staff accounts for the API's sign-in tests, with real PBKDF2 hashes. The password is random and made
/// once per test run, so no credential is written in the code (SonarQube S2068, SEC-13).
/// </summary>
public sealed class FakeStaff : IStaffRepository
{
    public static readonly string Password = $"Test-{Guid.NewGuid():N}-Aa1!";
    public const string AdminEmail = "admin.test@apexpost.example";
    public const string AuditorEmail = "auditor.test@apexpost.example";
    public const string ClerkEmail = "clerk.test@apexpost.example";
    public const string InactiveAdminEmail = "former.admin.test@apexpost.example";

    // PBKDF2 with 600 000 iterations is slow on purpose, so the hash is made once per test run.
    private static readonly Lazy<string> PasswordHash = new(() => new Pbkdf2PasswordHasher().Hash(Password));

    private readonly List<Staff> _staff =
    [
        Make("STF901", "Ada Testadmin", AdminEmail, StaffRole.Administrator),
        Make("STF902", "Abe Testauditor", AuditorEmail, StaffRole.Auditor),
        Make("STF903", "Cy Testclerk", ClerkEmail, StaffRole.CounterClerk),
        Make("STF904", "Fay Formeradmin", InactiveAdminEmail, StaffRole.Administrator, isActive: false),
    ];

    private static Staff Make(string id, string name, string email, StaffRole role, bool isActive = true) => new()
    {
        Id = id,
        Name = name,
        Email = email,
        Role = role,
        HomeBranchCode = new BranchCode("B001"),
        IsActive = isActive,
        PasswordHash = PasswordHash.Value,
    };

    public Task<Staff?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_staff.FirstOrDefault(staff => staff.Id == id));

    public Task<Staff?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        Task.FromResult(_staff.FirstOrDefault(staff => string.Equals(staff.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> EmailExistsAsync(string email, string? exceptStaffId, CancellationToken ct = default) =>
        Task.FromResult(_staff.Any(staff => string.Equals(staff.Email, email, StringComparison.OrdinalIgnoreCase) && staff.Id != exceptStaffId));

    public Task<IReadOnlyList<string>> GetAllIdsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>([.. _staff.Select(staff => staff.Id)]);

    public void Add(Staff staff) => throw new NotSupportedException();

    public void Update(Staff staff) => throw new NotSupportedException();
}
