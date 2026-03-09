using System;
using System.Collections.Generic;
using Kepri.Domain.DBModels;
using Kepri.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Kepri.Infrastructure.DB;

public partial class KepriDBContext : DbContext
{
    public KepriDBContext()
    {
    }

    public KepriDBContext(DbContextOptions<KepriDBContext> options)
        : base(options)
    {
        
    }

    public virtual DbSet<Customer> Customers { get; set; }

    public virtual DbSet<HuaweiDetail> HuaweiDetails { get; set; }

    public virtual DbSet<Installer> Installers { get; set; }

    public virtual DbSet<InverterType> InverterTypes { get; set; }

    public virtual DbSet<PvPlant> PvPlants { get; set; }

    public virtual DbSet<RealtimeDatum> RealtimeData { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<SolisDetail> SolisDetails { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure default values that cannot be handled by Data Annotations
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<HuaweiDetail>(entity =>
        {
            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.PlantCodes)
                .HasDefaultValueSql("''::text");
        });

        modelBuilder.Entity<Installer>(entity =>
        {
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<PvPlant>(entity =>
        {
            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<RealtimeDatum>(entity =>
        {
            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.Timestamp)
                .HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<SolisDetail>(entity =>
        {
            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
