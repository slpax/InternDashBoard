using InternDashBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Data;

public partial class InternDashBoardContext
{
    public virtual DbSet<EmailOutbox> EmailOutboxes
        { get; set; } = null!;

    public virtual DbSet<AccountSecurityToken>
        AccountSecurityTokens
        { get; set; } = null!;

    partial void OnModelCreatingPartial(
        ModelBuilder modelBuilder)
    {
        ConfigureEmailOutbox(modelBuilder);

        ConfigureAccountSecurityTokens(
            modelBuilder);
    }

    private static void ConfigureEmailOutbox(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.ToTable(
                "EmailOutbox",
                "notifications");

            entity.HasKey(e => e.EmailOutboxId);

            entity.Property(e => e.ToEmail)
                .HasMaxLength(320);

            entity.Property(e => e.Subject)
                .HasMaxLength(250);

            entity.Property(e => e.EventType)
                .HasMaxLength(100);

            entity.Property(e => e.DeduplicationKey)
                .HasMaxLength(250);

            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");

            entity.Property(e => e.LastError)
                .HasMaxLength(1000);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql(UtcNowSql());

            entity.HasIndex(e =>
                    e.DeduplicationKey)
                .IsUnique()
                .HasDatabaseName(
                    "UQ_EmailOutbox_DeduplicationKey");

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(
                    e => e.RecipientUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void
        ConfigureAccountSecurityTokens(
            ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<AccountSecurityToken>(
                entity =>
                {
                    entity.ToTable(
                        "AccountSecurityTokens",
                        "security");

                    entity.HasKey(e => e.TokenId);

                    entity.Property(e => e.Purpose)
                        .HasMaxLength(50);

                    entity.Property(e => e.TokenHash)
                        .HasMaxLength(64)
                        .IsFixedLength();

                    entity.Property(e =>
                            e.PendingEmail)
                        .HasMaxLength(320);

                    entity.Property(e => e.CreatedAt)
                        .HasDefaultValueSql(UtcNowSql());

                    entity.HasIndex(e => e.TokenHash)
                        .IsUnique()
                        .HasDatabaseName(
                            "UQ_AccountSecurityTokens_TokenHash");

                    entity.HasOne<User>()
                        .WithMany()
                        .HasForeignKey(e => e.UserId)
                        .OnDelete(
                            DeleteBehavior.Cascade);
                });
    }
}