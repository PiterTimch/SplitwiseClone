namespace SplitwiseClone.Infrastructure.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SplitwiseClone.Domain.Entities;

public class SplitwiseDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public SplitwiseDbContext(DbContextOptions<SplitwiseDbContext> options) : base(options)
    {
    }

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseSplit> ExpenseSplits => Set<ExpenseSplit>();
    public DbSet<Currency> Currencies => Set<Currency>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<IdentityRole<int>>().ToTable("AspNetRoles");
        modelBuilder.Entity<IdentityUserRole<int>>().ToTable("AspNetUserRoles");
        modelBuilder.Entity<IdentityUserClaim<int>>().ToTable("AspNetUserClaims");
        modelBuilder.Entity<IdentityUserLogin<int>>().ToTable("AspNetUserLogins");
        modelBuilder.Entity<IdentityRoleClaim<int>>().ToTable("AspNetRoleClaims");
        modelBuilder.Entity<IdentityUserToken<int>>().ToTable("AspNetUserTokens");

        modelBuilder.Entity<ApplicationUser>(builder =>
        {
            builder.ToTable("Application_User");
            builder.HasKey(u => u.Id);
            builder.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.LastName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.Email).IsRequired().HasMaxLength(150);
            builder.HasIndex(u => u.NormalizedEmail).IsUnique();
        });

        modelBuilder.Entity<Group>(builder =>
        {
            builder.ToTable("Group");
            builder.HasKey(g => g.Id);
            builder.Property(g => g.Name).IsRequired().HasMaxLength(100);
            builder.Property(g => g.CurrencyCode).IsRequired().HasMaxLength(3);
            builder.HasOne(g => g.Currency)
                .WithMany(c => c.Groups)
                .HasForeignKey(g => g.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Currency>(builder =>
        {
            builder.ToTable("Currency");
            builder.HasKey(currency => currency.Code);
            builder.Property(currency => currency.Code).HasMaxLength(3).IsRequired();
            builder.Property(currency => currency.Name).HasMaxLength(100).IsRequired();
            builder.HasData(
                new Currency { Code = "EUR", Name = "Euro" },
                new Currency { Code = "PLN", Name = "Polish złoty" },
                new Currency { Code = "UAH", Name = "Ukrainian hryvnia" },
                new Currency { Code = "USD", Name = "US dollar" });
        });

        modelBuilder.Entity<GroupMember>(builder =>
        {
            builder.ToTable("Group_Member");
            builder.HasKey(gm => new { gm.GroupId, gm.UserId });

            builder.HasOne(gm => gm.Group)
                .WithMany(g => g.Members)
                .HasForeignKey(gm => gm.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(gm => gm.User)
                .WithMany(u => u.GroupMembers)
                .HasForeignKey(gm => gm.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Expense>(builder =>
        {
            builder.ToTable("Expense");
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Description).IsRequired().HasMaxLength(255);
            builder.Property(e => e.TotalCost).HasPrecision(18, 2).IsRequired();
            builder.Property(e => e.OriginalAmount).HasPrecision(18, 2).IsRequired();
            builder.Property(e => e.OriginalCurrencyCode).HasMaxLength(3).IsRequired();
            builder.Property(e => e.ExchangeRate).HasPrecision(18, 6).IsRequired();
            builder.Property(e => e.GroupCurrencyCode).HasMaxLength(3).IsRequired();
            builder.Property(e => e.ReceiptKey).HasMaxLength(300);
            builder.Property(e => e.ReceiptContentType).HasMaxLength(100);
            builder.Property(e => e.ReceiptFileName).HasMaxLength(255);

            builder.HasOne(e => e.OriginalCurrency)
                .WithMany(c => c.OriginalExpenses)
                .HasForeignKey(e => e.OriginalCurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.GroupCurrency)
                .WithMany(c => c.GroupExpenses)
                .HasForeignKey(e => e.GroupCurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.Group)
                .WithMany(g => g.Expenses)
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(e => e.CreatedByUser)
                .WithMany(u => u.ExpensesCreated)
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExpenseSplit>(builder =>
        {
            builder.ToTable("Expense_Split");
            builder.HasKey(es => es.Id);
            builder.Property(es => es.PaidShare).HasPrecision(18, 2).IsRequired();
            builder.Property(es => es.OwedShare).HasPrecision(18, 2).IsRequired();

            builder.HasOne(es => es.Expense)
                .WithMany(e => e.Splits)
                .HasForeignKey(es => es.ExpenseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(es => es.User)
                .WithMany(u => u.ExpenseSplits)
                .HasForeignKey(es => es.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
