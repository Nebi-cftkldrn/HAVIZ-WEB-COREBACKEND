using Microsoft.EntityFrameworkCore;
using WeatherCoreApi.Models.Entities; // tek namespace öneriyorum
using WeatherCoreApi.Models.Views;

namespace WeatherCoreApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<locations> locations => Set<locations>();
    public DbSet<weather_forecasts> weather_forecasts => Set<weather_forecasts>();
    public DbSet<weather_observations> weather_observations => Set<weather_observations>();
    public DbSet<users> users => Set<users>();
    public DbSet<roles> roles => Set<roles>();
    public DbSet<api_log> api_log => Set<api_log>();
    public DbSet<jobs> jobs => Set<jobs>();
    public DbSet<job_log> job_log => Set<job_log>();

    // =======================================================
    // View'lar (Read-Only)
    // =======================================================
    public DbSet<vw_next_3days_forecast_latest> vw_next_3days_forecast_latest => Set<vw_next_3days_forecast_latest>();
    public DbSet<vw_users_masked> vw_users_masked => Set<vw_users_masked>();
    public DbSet<vw_api_log_masked> vw_api_log_masked => Set<vw_api_log_masked>();
    public DbSet<vw_current_weather> vw_current_weather => Set<vw_current_weather>();
    public DbSet<vw_today_hourly_forecast> vw_today_hourly_forecast => Set<vw_today_hourly_forecast>();
    public DbSet<vw_next_3days_forecast> vw_next_3days_forecast => Set<vw_next_3days_forecast>();
    public DbSet<vw_observations_last_7days> vw_observations_last_7days => Set<vw_observations_last_7days>();
    public DbSet<vw_api_usage_daily> vw_api_usage_daily => Set<vw_api_usage_daily>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<locations>(e =>
        {
            e.ToTable("locations");
            e.HasKey(x => x.location_id);
        });

        mb.Entity<weather_forecasts>(e =>
        {
            e.ToTable("weather_forecasts");
            e.HasKey(x => x.forecast_id);

            e.HasOne(x => x.location)
             .WithMany(l => l.weather_forecasts)
             .HasForeignKey(x => x.location_id)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<weather_observations>(e =>
        {
            e.ToTable("weather_observations");
            e.HasKey(x => x.observation_id);

            e.HasOne(x => x.location)
             .WithMany(l => l.weather_observations)
             .HasForeignKey(x => x.location_id)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<roles>(e =>
        {
            e.ToTable("roles");
            e.HasKey(x => x.role_id);

            e.Property(x => x.role_id).HasColumnName("role_id");
            e.Property(x => x.role_name).HasColumnName("role_name").HasMaxLength(20).IsRequired();

            e.HasIndex(x => x.role_name).IsUnique();
        });

        mb.Entity<users>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.user_id);

            e.Property(x => x.user_id).HasColumnName("user_id");
            e.Property(x => x.full_name).HasColumnName("full_name").HasMaxLength(120).IsRequired();
            e.Property(x => x.email).HasColumnName("email").HasMaxLength(190).IsRequired();
            e.Property(x => x.password_hash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.role_id).HasColumnName("role_id").IsRequired();
            e.Property(x => x.is_active).HasColumnName("is_active").IsRequired();

            e.Property(x => x.created_at)
             .HasColumnName("created_at")
             .HasDefaultValueSql("CURRENT_TIMESTAMP");

            e.HasIndex(x => x.email).IsUnique();

            e.HasOne(x => x.role)
             .WithMany(r => r.users)
             .HasForeignKey(x => x.role_id)
             .OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<api_log>(e =>
        {
            e.ToTable("api_log");
            e.HasKey(x => x.api_log_id);

            e.Property(x => x.api_log_id).HasColumnName("api_log_id");
            e.Property(x => x.user_id).HasColumnName("user_id");

            e.Property(x => x.endpoint).HasColumnName("endpoint").HasMaxLength(200).IsRequired();
            e.Property(x => x.method).HasColumnName("method").HasMaxLength(10).IsRequired();

            e.Property(x => x.request_ts).HasColumnName("request_ts");
            e.Property(x => x.status_code).HasColumnName("status_code");
            e.Property(x => x.response_ms).HasColumnName("response_ms");

            e.Property(x => x.client_ip).HasColumnName("client_ip").HasMaxLength(45);
            e.Property(x => x.error_message).HasColumnName("error_message").HasMaxLength(500);

            // FK: api_log.user_id -> users.user_id (ON DELETE SET NULL)
            e.HasOne(x => x.user)
             .WithMany() // users tarafında koleksiyon tutmak istersen: ICollection<api_log> api_logs
             .HasForeignKey(x => x.user_id)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(x => x.request_ts).HasDatabaseName("ix_api_log_request_ts");
            e.HasIndex(x => new { x.endpoint, x.request_ts }).HasDatabaseName("ix_api_log_endpoint_ts");
        });

        mb.Entity<jobs>(e =>
        {
            e.ToTable("jobs");
            e.HasKey(x => x.job_id);

            e.Property(x => x.job_id).HasColumnName("job_id");
            e.Property(x => x.job_name).HasColumnName("job_name").HasMaxLength(100).IsRequired();
            e.Property(x => x.schedule).HasColumnName("schedule").HasMaxLength(100);
            e.Property(x => x.is_active).HasColumnName("is_active").IsRequired();
            e.Property(x => x.created_at).HasColumnName("created_at");

            e.HasIndex(x => x.job_name).IsUnique().HasDatabaseName("uq_jobs_job_name");
        });

        mb.Entity<job_log>(e =>
        {
            e.ToTable("job_log");
            e.HasKey(x => x.job_log_id);

            e.Property(x => x.job_log_id).HasColumnName("job_log_id");
            e.Property(x => x.job_id).HasColumnName("job_id");

            e.Property(x => x.started_at).HasColumnName("started_at");
            e.Property(x => x.ended_at).HasColumnName("ended_at");

            // ENUM('SUCCESS','FAIL') -> string
            e.Property(x => x.status).HasColumnName("status").HasMaxLength(10).IsRequired();

            e.Property(x => x.details).HasColumnName("details").HasMaxLength(1000);

            e.HasOne(x => x.job)
             .WithMany(j => j.job_logs)
             .HasForeignKey(x => x.job_id)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new { x.job_id, x.started_at }).HasDatabaseName("ix_job_log_job_started");
        });

        // =======================================================
        // View Tanımlamaları
        // =======================================================

        mb.Entity<vw_next_3days_forecast_latest>(e =>
        {
            e.ToView("vw_next_3days_forecast_latest");
            e.HasNoKey();
        });

        mb.Entity<vw_users_masked>(e =>
        {
            e.ToView("vw_users_masked");
            e.HasNoKey();
        });

        mb.Entity<vw_api_log_masked>(e =>
        {
            e.ToView("vw_api_log_masked");
            e.HasNoKey();
        });

        mb.Entity<vw_current_weather>(e =>
        {
            e.ToView("vw_current_weather");
            e.HasNoKey();
        });

        mb.Entity<vw_today_hourly_forecast>(e =>
        {
            e.ToView("vw_today_hourly_forecast");
            e.HasNoKey();
        });

        mb.Entity<vw_next_3days_forecast>(e =>
        {
            e.ToView("vw_next_3days_forecast");
            e.HasNoKey();
        });

        mb.Entity<vw_observations_last_7days>(e =>
        {
            e.ToView("vw_observations_last_7days");
            e.HasNoKey();
        });

        mb.Entity<vw_api_usage_daily>(e =>
        {
            e.ToView("vw_api_usage_daily");
            e.HasNoKey();
        });
    }
}

