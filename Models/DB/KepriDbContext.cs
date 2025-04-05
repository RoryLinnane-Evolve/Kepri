using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace KepriAPI.Models.DB;

public partial class KepriDbContext : DbContext
{
    public KepriDbContext(DbContextOptions<KepriDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Customer> Customers { get; set; }

    public virtual DbSet<Install> Installs { get; set; }

    public virtual DbSet<Installer> Installers { get; set; }

    public virtual DbSet<License> Licenses { get; set; }

    public virtual DbSet<PvPlant> PvPlants { get; set; }

    public virtual DbSet<RealtimeDatum> RealtimeData { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasPostgresEnum("auth", "aal_level", new[] { "aal1", "aal2", "aal3" })
            .HasPostgresEnum("auth", "code_challenge_method", new[] { "s256", "plain" })
            .HasPostgresEnum("auth", "factor_status", new[] { "unverified", "verified" })
            .HasPostgresEnum("auth", "factor_type", new[] { "totp", "webauthn", "phone" })
            .HasPostgresEnum("auth", "one_time_token_type", new[] { "confirmation_token", "reauthentication_token", "recovery_token", "email_change_token_new", "email_change_token_current", "phone_change_token" })
            .HasPostgresEnum("pgsodium", "key_status", new[] { "default", "valid", "invalid", "expired" })
            .HasPostgresEnum("pgsodium", "key_type", new[] { "aead-ietf", "aead-det", "hmacsha512", "hmacsha256", "auth", "shorthash", "generichash", "kdf", "secretbox", "secretstream", "stream_xchacha20" })
            .HasPostgresEnum("realtime", "action", new[] { "INSERT", "UPDATE", "DELETE", "TRUNCATE", "ERROR" })
            .HasPostgresEnum("realtime", "equality_op", new[] { "eq", "neq", "lt", "lte", "gt", "gte", "in" })
            .HasPostgresExtension("extensions", "pg_stat_statements")
            .HasPostgresExtension("extensions", "pgcrypto")
            .HasPostgresExtension("extensions", "pgjwt")
            .HasPostgresExtension("extensions", "uuid-ossp")
            .HasPostgresExtension("graphql", "pg_graphql")
            .HasPostgresExtension("pgsodium", "pgsodium")
            .HasPostgresExtension("timescaledb")
            .HasPostgresExtension("vault", "supabase_vault");

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("customers_pkey");

            entity.ToTable("customers");

            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Name).HasColumnName("name");
        });

        modelBuilder.Entity<Install>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("Installs_pkey");

            entity.ToTable("installs");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.ExpiryDate).HasColumnName("expiry_date");
            entity.Property(e => e.InstallerId).HasColumnName("installer_id");
            entity.Property(e => e.Licensed)
                .HasDefaultValue(false)
                .HasComment("Is the persons license active")
                .HasColumnName("licensed");

            entity.HasOne(d => d.Customer).WithMany(p => p.Installs)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("installs_customer_id_fkey");

            entity.HasOne(d => d.Installer).WithMany(p => p.Installs)
                .HasForeignKey(d => d.InstallerId)
                .HasConstraintName("installs_installer_id_fkey");
        });

        modelBuilder.Entity<Installer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("installers_pkey");

            entity.ToTable("installers");

            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.CompanyName).HasColumnName("company_name");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.RegistrationId).HasColumnName("registration_id");
            entity.Property(e => e.RepresentativeName).HasColumnName("representative_name");
        });

        modelBuilder.Entity<License>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("licenses_pkey");

            entity.ToTable("licenses", tb => tb.HasComment("Stores all the various licenes"));

            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.InstallId).HasColumnName("install_id");
            entity.Property(e => e.InstallerId).HasColumnName("installer_id");
            entity.Property(e => e.IsActive).HasColumnName("is_active");
            entity.Property(e => e.LicenseCost).HasColumnName("license_cost");
            entity.Property(e => e.LicenseType).HasColumnName("license_type");

            entity.HasOne(d => d.Customer).WithMany(p => p.Licenses)
                .HasForeignKey(d => d.CustomerId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("licenses_customer_id_fkey");

            entity.HasOne(d => d.Install).WithMany(p => p.Licenses)
                .HasForeignKey(d => d.InstallId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("licenses_install_id_fkey");

            entity.HasOne(d => d.Installer).WithMany(p => p.Licenses)
                .HasForeignKey(d => d.InstallerId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("licenses_installer_id_fkey");
        });

        modelBuilder.Entity<PvPlant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pv_plants_pkey");

            entity.ToTable("pv_plants");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("id");
            entity.Property(e => e.Address).HasColumnName("address");
            entity.Property(e => e.Azimuth).HasColumnName("azimuth");
            entity.Property(e => e.BatteryCapacity).HasColumnName("battery_capacity");
            entity.Property(e => e.BatteryChargeSpeed).HasColumnName("battery_charge_speed");
            entity.Property(e => e.BatteryDischargeSpeed).HasColumnName("battery_discharge_speed");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.InstallId).HasColumnName("install_id");
            entity.Property(e => e.InverterCapacityAc).HasColumnName("inverter_capacity_AC");
            entity.Property(e => e.IpAddress).HasColumnName("ip_address");
            entity.Property(e => e.Latitude).HasColumnName("latitude");
            entity.Property(e => e.Longitude).HasColumnName("longitude");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.PanelsCapacityDc).HasColumnName("panels_capacity_DC");
            entity.Property(e => e.PlantCodes).HasColumnName("plant_codes");
            entity.Property(e => e.SolcastApiKey).HasColumnName("solcast_api_key");
            entity.Property(e => e.SolcastResourceId).HasColumnName("solcast_resource_id");
            entity.Property(e => e.Tilt).HasColumnName("tilt");

            entity.HasOne(d => d.Install).WithMany(p => p.PvPlants)
                .HasForeignKey(d => d.InstallId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("pv_plants_install_id_fkey");
        });

        modelBuilder.Entity<RealtimeDatum>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("realtime-data_pkey");

            entity.ToTable("realtime_data");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("id");
            entity.Property(e => e.BatteryDod).HasColumnName("battery_dod");
            entity.Property(e => e.BatteryPower).HasColumnName("battery_power");
            entity.Property(e => e.BatterySoc).HasColumnName("battery_soc");
            entity.Property(e => e.DayIncome).HasColumnName("day_income");
            entity.Property(e => e.LoadPower).HasColumnName("load_power");
            entity.Property(e => e.MeterPower).HasColumnName("meter_power");
            entity.Property(e => e.PlantId).HasColumnName("plant_id");
            entity.Property(e => e.PvPower).HasColumnName("pv_power");
            entity.Property(e => e.Timestamp)
                .HasDefaultValueSql("now()")
                .HasColumnName("timestamp");

            entity.HasOne(d => d.Plant).WithMany(p => p.RealtimeData)
                .HasForeignKey(d => d.PlantId)
                .HasConstraintName("realtime-data_plant_id_fkey");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("roles_pkey");

            entity.ToTable("roles");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Name).HasColumnName("name");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("user_roles_pkey");

            entity.ToTable("user_roles");

            entity.Property(e => e.UserId)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("user_id");
            entity.Property(e => e.RoleId).HasColumnName("role_id");

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.RoleId)
                .HasConstraintName("user_roles_role_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
