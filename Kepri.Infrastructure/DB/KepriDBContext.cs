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

            entity.ToTable("customers", "kepri");

            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Name).HasColumnName("name");
        });

        modelBuilder.Entity<HuaweiDetail>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("huawei_details_pkey");

            entity.ToTable("huawei_details", "kepri");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("id");
            entity.Property(e => e.IpAddress).HasColumnName("ip_address");
            entity.Property(e => e.PlantCodes)
                .HasDefaultValueSql("''::text")
                .HasColumnName("plant_codes");
            entity.Property(e => e.SystemCode).HasColumnName("system_code");
            entity.Property(e => e.UserName).HasColumnName("user_name");
            entity.Property(e => e.BatteryDeviceNumber).HasColumnName("battery_device_number");
        });

        modelBuilder.Entity<Installer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("installers_pkey");

            entity.ToTable("installers", "kepri");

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

        modelBuilder.Entity<InverterType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("inverter_types_pkey");

            entity.ToTable("inverter_types", "kepri");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name");
        });

        modelBuilder.Entity<PvPlant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pv_plants_pkey");

            entity.ToTable("pv_plants", "kepri");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("id");
            entity.Property(e => e.Azimuth).HasColumnName("azimuth");
            entity.Property(e => e.BatteryCapacity).HasColumnName("battery_capacity");
            entity.Property(e => e.BatteryChargeRateAc).HasColumnName("battery_charge_rateAC");
            entity.Property(e => e.BatteryChargeRateDc).HasColumnName("battery_charge_rateDC");
            entity.Property(e => e.BatteryDischargeRate).HasColumnName("battery_discharge_rate");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.InstallerId).HasColumnName("installer_id");
            entity.Property(e => e.InverterCapacityAc).HasColumnName("inverter_capacityAC");
            entity.Property(e => e.InverterTypeId).HasColumnName("inverter_type_id");
            entity.Property(e => e.Latitude).HasColumnName("latitude");
            entity.Property(e => e.LocationDescription).HasColumnName("location_description");
            entity.Property(e => e.Longitude).HasColumnName("longitude");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.PanelsCapacityDc).HasColumnName("panels_capacityDC");
            entity.Property(e => e.SolcastApiKey).HasColumnName("solcast_api_key");
            entity.Property(e => e.SolcastResourceId).HasColumnName("solcast_resource_id");
            entity.Property(e => e.Tilt).HasColumnName("tilt");
            entity.Property(e => e.NightRateStart).HasColumnName("night_rate_start");
            entity.Property(e => e.NightRateEnd).HasColumnName("night_rate_end");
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
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("roles_pkey");

            entity.ToTable("roles", "kepri");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Name).HasColumnName("name");
        });

        modelBuilder.Entity<SolisDetail>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("solis_details_pkey");

            entity.ToTable("solis_details", "kepri");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("id");
            entity.Property(e => e.SolisApiKey).HasColumnName("solis_api_key");
            entity.Property(e => e.SolisApiSecret).HasColumnName("solis_api_secret");
            entity.Property(e => e.StationId).HasColumnName("station_id");
            entity.Property(e => e.InverterSerialNumber).HasColumnName("inverter_sn");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("user_roles", "kepri");

            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.UserId)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("user_id");

            entity.HasOne(d => d.Role).WithMany()
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("user_roles_role_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
