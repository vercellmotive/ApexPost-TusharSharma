using System.Text.Json;
using ApexPost.Domain.Entities;
using ApexPost.Domain.Enums;
using ApexPost.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Infrastructure.Persistence;

// Fictional demo data only. Reference tables come from migrations; this adds the operational rows once.
public sealed class DatabaseSeeder(ApexPostDbContext db)
{
    public const int MinimumHistoricalTransactions = 200;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<bool> SeedAsync(CancellationToken ct = default)
    {
        if (await db.Branches.AnyAsync(ct))
        {
            return false;
        }

        var branches = await ReadAsync<Branch>("branch.json", ct);
        var staff = await ReadAsync<Staff>("staff.json", ct);
        var products = await ReadAsync<Product>("product.json", ct);
        var stock = await ReadAsync<BranchStock>("branchstock.json", ct);
        var seeded = await ReadAsync<Transaction>("transaction.json", ct);

        // Several saves make up one seed, so a failure part-way must leave the database empty, not half-seeded.
        await new UnitOfWork(db).ExecuteInTransactionAsync(async token =>
        {
            // The execution strategy may retry this delegate, so each attempt starts from a clean tracker.
            db.ChangeTracker.Clear();
            db.Branches.AddRange(branches.Select(PersistenceMapper.ToRecord));
            db.Products.AddRange(products.Select(PersistenceMapper.ToRecord));
            await db.SaveChangesAsync(token);
            db.Staff.AddRange(staff);
            db.BranchStock.AddRange(stock);
            await db.SaveChangesAsync(token);

            var transactions = BuildHistory(branches, staff, products, seeded, DateTimeOffset.UtcNow);
            db.CounterTransactions.AddRange(transactions.Select(PersistenceMapper.ToRecord));
            await db.SaveChangesAsync(token);
        }, ct);
        return true;
    }

    // Deterministic, so every install gets comparable report totals.
    public static IReadOnlyList<Transaction> BuildHistory(
        IReadOnlyList<Branch> branches,
        IReadOnlyList<Staff> staff,
        IReadOnlyList<Product> products,
        IReadOnlyList<Transaction> seeded,
        DateTimeOffset now)
    {
        var random = new Random(20260601);
        var branchByCode = branches.ToDictionary(branch => branch.Id);
        var history = seeded.Select(transaction => Transaction.Rehydrate(
            transaction.Id,
            transaction.BranchCode,
            transaction.CounterId,
            transaction.ClerkStaffId,
            transaction.Status,
            transaction.LineItems,
            transaction.PaymentMethod,
            transaction.CreatedAt,
            branchByCode[transaction.BranchCode].LocalDate(transaction.CreatedAt),
            transaction.VoidReason,
            transaction.VoidedByManagerId,
            transaction.InventoryRestocked)).ToList();
        var paymentMethods = new[] { "Cash", "Card", "EFTPOS" };
        var levels = Enum.GetValues<ServiceLevel>();

        // Week 6 (A1): the loop body was one method with a cognitive complexity of 30 (S3776). Each kind of line is now
        // its own method. The random calls happen in exactly the same order, so the history is unchanged:
        // BuildHistory_FixedInputs_GivesTheSameHistoryAsBeforeTheRefactor pins it.
        while (history.Count < MinimumHistoricalTransactions + 20)
        {
            var branch = branches[random.Next(branches.Count)];
            var clerks = staff.Where(person => person.HomeBranchCode == branch.Id && person.Role == StaffRole.CounterClerk).ToList();
            var occurredAt = now.AddDays(-random.Next(1, 90)).AddMinutes(-random.Next(0, 480));
            var lines = RetailLines(random, products);
            if (random.Next(3) == 0)
            {
                lines.Add(ShippingLine(random, levels));
            }

            if (random.Next(5) == 0)
            {
                lines.AddRange(MoneyOrderLines(random));
            }

            var isReversed = random.Next(20) == 0;
            var managers = staff.Where(person => person.HomeBranchCode == branch.Id && person.Role == StaffRole.BranchManager).ToList();
            var status = isReversed && managers.Count > 0 ? ReversalStatus(random) : TransactionStatus.Paid;
            var counter = branch.CounterTerminals[random.Next(branch.CounterTerminals.Count)];
            var clerk = clerks.Count > 0 ? clerks[random.Next(clerks.Count)].Id : staff.First(person => person.HomeBranchCode == branch.Id).Id;
            var paymentMethod = paymentMethods[random.Next(paymentMethods.Length)];
            history.Add(HistoricalSale(branch, counter, clerk, status, lines, paymentMethod, occurredAt, managers));
        }

        return history;
    }

    private static Transaction HistoricalSale(
        Branch branch,
        string counter,
        string clerk,
        TransactionStatus status,
        List<TransactionLineItem> lines,
        string paymentMethod,
        DateTimeOffset occurredAt,
        List<Staff> managers)
    {
        var reversed = status != TransactionStatus.Paid;
        return Transaction.Rehydrate(
            Guid.NewGuid(),
            branch.Id,
            counter,
            clerk,
            status,
            lines,
            paymentMethod,
            occurredAt,
            branch.LocalDate(occurredAt),
            reversed ? "Demo reversal" : null,
            reversed ? managers[0].Id : null,
            reversed);
    }

    // One to three retail products, without repeating a product.
    private static List<TransactionLineItem> RetailLines(Random random, IReadOnlyList<Product> products)
    {
        var lines = new List<TransactionLineItem>();
        foreach (var _ in Enumerable.Range(0, random.Next(1, 4)))
        {
            var product = products[random.Next(products.Count)];
            if (lines.TrueForAll(line => line.ProductSku != product.Id))
            {
                lines.Add(new TransactionLineItem(Guid.NewGuid(), product.Name, LineItemType.RetailProduct, random.Next(1, 4), product.UnitPrice, product.TaxCategory, product.Id));
            }
        }

        return lines;
    }

    private static TransactionLineItem ShippingLine(Random random, ServiceLevel[] levels)
    {
        var level = levels[random.Next(levels.Length)];
        return new TransactionLineItem(
            Guid.NewGuid(),
            $"Shipping: {level}",
            LineItemType.ParcelShipping,
            1,
            new Money(12.50m + random.Next(0, 15)),
            TaxCategory.Exempt,
            Shipping: new ShippingDetails(true, Weight.FromKilograms(1m + random.Next(0, 1)), new Dimensions(30, 20, 10), $"Zone {random.Next(1, 11)}", level));
    }

    // A money order, and the identity check a high-value one needs.
    private static IEnumerable<TransactionLineItem> MoneyOrderLines(Random random)
    {
        var amount = new Money(random.Next(0, 4) == 0 ? 1500m : 50m + random.Next(0, 400));
        var fee = new Money(10m);
        var lines = new List<TransactionLineItem>
        {
            new(Guid.NewGuid(), "Money order", LineItemType.MoneyOrder, 1, amount + fee, TaxCategory.Exempt, MoneyOrder: new MoneyOrderDetails(amount, "Demo Sender", "Demo Recipient", fee)),
        };
        if (amount.Amount > 1000m)
        {
            lines.Add(new TransactionLineItem(
                Guid.NewGuid(),
                "Identity verification",
                LineItemType.IdentityVerification,
                1,
                Money.Zero,
                TaxCategory.Exempt,
                IdVerification: IdVerificationDetails.FromDocumentNumber(DocumentType.Passport, $"DEMO{random.Next(100000, 999999)}", true)));
        }

        return lines;
    }

    // Was a nested ternary (S3358). Called only for a reversed sale at a branch with a manager, as before.
    private static TransactionStatus ReversalStatus(Random random) =>
        random.Next(2) == 0 ? TransactionStatus.Voided : TransactionStatus.Refunded;

    private static async Task<List<T>> ReadAsync<T>(string fileName, CancellationToken ct)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", fileName);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, ct)
            ?? throw new InvalidOperationException($"Seed file {fileName} is empty.");
    }
}
