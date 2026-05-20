using Microsoft.EntityFrameworkCore;
using OrchestratorService.Database.Entities;

namespace OrchestratorService.Database.Context;

public partial class Context : DbContext
{
    public Context()
    {
    }

    public Context(DbContextOptions<Context> options)
        : base(options)
    {
    }

    public virtual DbSet<EntrySaga> EntrySagas { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (optionsBuilder.IsConfigured)
        {
            return;
        }

        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__OrchestratorDb") ??
            "server=localhost;port=3306;database=OrchestratorServicedb;user id=Orchestrator;password=Orchestrator";

        optionsBuilder.UseMySql(
            connectionString,
            Microsoft.EntityFrameworkCore.ServerVersion.Parse("8.1.0-mysql")
        );
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_0900_ai_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<EntrySaga>(entity =>
        {
            entity.HasKey(e => e.SagaId).HasName("PRIMARY");

            entity.HasIndex(e => e.TicketId, "IX_EntrySagas_TicketId").IsUnique();

            entity.Property(e => e.SagaId).HasColumnName("sagaId");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp")
                .HasColumnName("createdAt");
            entity.Property(e => e.ArtistName)
                .HasMaxLength(120)
                .HasColumnName("artistName");
            entity.Property(e => e.ProcessedEventIds).HasColumnName("processedEventIds");
            entity.Property(e => e.Result)
                .HasMaxLength(100)
                .HasColumnName("result");
            entity.Property(e => e.StageName)
                .HasMaxLength(120)
                .HasColumnName("stageName");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasColumnName("status");
            entity.Property(e => e.TicketCode)
                .HasMaxLength(50)
                .HasColumnName("ticketCode");
            entity.Property(e => e.TicketId).HasColumnName("ticketId");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp")
                .HasColumnName("updatedAt");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

/*
create table EntrySagas
(
    sagaId             char(36)    not null
        primary key,
    ticketId           char(36)    not null,
    ticketCode         varchar(50) not null,
    status             varchar(50) not null,
    result             varchar(100) null,
    stageName          varchar(120) null,
    artistName         varchar(120) null,
    createdAt          timestamp   not null,
    updatedAt          timestamp   not null,
    processedEventIds  longtext    not null,
    unique key IX_EntrySagas_TicketId (ticketId)
);


drop user 'Orchestrator';
CREATE USER 'Orchestrator' IDENTIFIED BY 'Orchestrator';
GRANT ALL PRIVILEGES ON OrchestratorServicedb.* TO 'Orchestrator';
*/
