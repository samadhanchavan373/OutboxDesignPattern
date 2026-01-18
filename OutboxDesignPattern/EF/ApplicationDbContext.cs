using Microsoft.EntityFrameworkCore;
using OutboxDesignPattern.Entities;
using OutboxDesignPattern.Models;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace OutboxDesignPattern.EF
{
    public class ApplicationDbContext : DbContext
    {
        public DbSet<Order> Orders { get; set; }
        public DbSet<OutboxEvent> OutboxEvents { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("Data Source=DESKTOP-116A5VG;Initial Catalog=DesignPattern;Integrated Security=True;Encrypt=False;Trust Server Certificate=True");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OutboxEvent>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.EventType)
                      .IsRequired()
                      .HasMaxLength(200);

                entity.Property(e => e.EventData)
                      .IsRequired();

                entity.Property(e => e.CreatedAt)
                      .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(e => e.IsProcessed)
                      .HasDefaultValue(false);

                entity.Property(e => e.RetryCount)
                      .HasDefaultValue(0);

                entity.HasIndex(e => e.IsProcessed);

                entity.Property(e => e.ErrorMessage).IsRequired(false);
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.CustomerEmail)
                      .IsRequired()
                      .HasMaxLength(250);

                entity.Property(e => e.TotalAmount)
                      .HasColumnType("decimal(18,2)");

                entity.Property(e => e.CreatedAt)
                      .HasDefaultValueSql("GETUTCDATE()");
            });
        }
    }

}
