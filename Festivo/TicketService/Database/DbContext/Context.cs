using Microsoft.EntityFrameworkCore;
using TicketService.Database.Entities;

namespace TicketService.Database.DbContext;

public partial class Context : Microsoft.EntityFrameworkCore.DbContext
{
    public Context()
    {
    }

    public Context(DbContextOptions<Context> options)
        : base(options)
    {
    }

    public virtual DbSet<Ticket> Tickets { get; set; }
    public virtual DbSet<OutboxTicket> OutboxTickets { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (optionsBuilder.IsConfigured)
        {
            return;
        }

        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__TicketDb") ??
            "server=localhost;port=3306;database=TicketServicedb;user id=Ticket;password=Ticket";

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

        modelBuilder.Entity<OutboxTicket>(entity =>
        {
            entity.HasKey(e => e.TicketId).HasName("PRIMARY");

            entity.ToTable("OutboxTicket");

            entity.Property(e => e.TicketId)
                .ValueGeneratedOnAdd()
                .HasColumnName("ticketId")
                .UseCollation("ascii_general_ci")
                .HasCharSet("ascii");
            entity.Property(e => e.Sent).HasColumnName("sent");

            entity.HasOne(d => d.Ticket).WithOne(p => p.OutboxTicket)
                .HasForeignKey<OutboxTicket>(d => d.TicketId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("OutboxTicket_Tickets_ticketId_fk");
        });
        
        modelBuilder.Entity<OutboxTicket>().Navigation(x => x.Ticket).AutoInclude();

        modelBuilder.Entity<Ticket>().Navigation(x => x.OutboxTicket).AutoInclude();

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasKey(e => e.TicketId).HasName("PRIMARY");

            entity.Property(e => e.TicketId)
                .HasColumnName("ticketId")
                .UseCollation("ascii_general_ci")
                .HasCharSet("ascii");
            entity.Property(e => e.PurchasedAt)
                .HasColumnType("timestamp")
                .HasColumnName("purchasedAt");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasColumnName("status");
            entity.Property(e => e.TicketCode)
                .HasMaxLength(50)
                .HasColumnName("ticketCode");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

/*
 
create table Tickets
(
    ticketId    char(36)    not null
        primary key,
    ticketCode  varchar(50) not null,
    status      varchar(50) not null,
    purchasedAt timestamp   not null
);

drop user 'Ticket';
CREATE USER 'Ticket' IDENTIFIED BY 'Ticket';
GRANT ALL PRIVILEGES ON TicketServicedb.* TO 'Ticket';
GRANT ALL PRIVILEGES ON Tickets TO 'Ticket';

*/
