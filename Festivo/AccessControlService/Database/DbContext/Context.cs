
using AccessControlService.Database.Entities;
using Microsoft.EntityFrameworkCore;


namespace AccessControlService.Database.DbContext;

public partial class Context : Microsoft.EntityFrameworkCore.DbContext
{
    public Context()
    {
    }

    public Context(DbContextOptions<Context> options)
        : base(options)
    {
    }

    public virtual DbSet<ScanLog> ScanLogs { get; set; }

    public virtual DbSet<TicketStatus> TicketStatuses { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (optionsBuilder.IsConfigured)
        {
            return;
        }

        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AccessControlDb") ??
            "server=localhost;port=3306;database=AccessControlServicedb;user id=AccessControl;password=AccessControl";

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

        modelBuilder.Entity<ScanLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("ScanLog");

            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.GateId)
                .HasMaxLength(50)
                .HasColumnName("gateId");
            entity.Property(e => e.Reason)
                .HasMaxLength(50)
                .HasColumnName("reason");
            entity.Property(e => e.Result)
                .HasMaxLength(50)
                .HasColumnName("result");
            entity.Property(e => e.ScanType)
                .HasMaxLength(50)
                .HasColumnName("scanType");
            entity.Property(e => e.ScannedAt)
                .HasColumnType("timestamp")
                .HasColumnName("scannedAt");
            entity.Property(e => e.TicketCode)
                .HasMaxLength(50)
                .HasColumnName("ticketCode");
        });

        modelBuilder.Entity<TicketStatus>(entity =>
        {
            entity.HasKey(e => e.TicketCode).HasName("PRIMARY");

            entity.ToTable("TicketStatus");

            entity.Property(e => e.TicketId)
                .HasColumnName("ticketId");
            entity.Property(e => e.TicketCode)
                .HasMaxLength(50)
                .HasColumnName("ticketCode");
            entity.Property(e => e.IsInside).HasColumnName("isInside");
            entity.Property(e => e.LastGateId)
                .HasMaxLength(50)
                .HasColumnName("lastGateId");
            entity.Property(e => e.LastUpdatedAt)
                .HasColumnType("timestamp")
                .HasColumnName("lastUpdatedAt");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

/*

create table ScanLog
(
    id         char(36)         not null
        primary key,
    ticketCode varchar(50) not null,
    gateId     varchar(50) not null,
    scanType   varchar(50) not null,
    result     varchar(50) not null,
    reason     varchar(50) not null,
    scannedAt  timestamp   not null
);

create table TicketStatus
(
    ticketId      char(36)    not null,
    ticketCode    varchar(50) not null
        primary key,
    isInside      tinyint(1)  not null,
    lastGateId    varchar(50) not null,
    lastUpdatedAt timestamp   not null
);


drop user 'AccessControl';
CREATE USER 'AccessControl' IDENTIFIED BY 'AccessControl';

GRANT ALL PRIVILEGES ON TicketStatus TO 'AccessControl';
GRANT ALL PRIVILEGES ON ScanLog TO 'AccessControl';
GRANT ALL PRIVILEGES  ON AccessControlServicedb.* TO 'AccessControl'
 */
