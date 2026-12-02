using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UserRolesIA.Models;

namespace UserRolesIA.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<Users>(options)
{
    public DbSet<TicketStatus> TicketStatus => Set<TicketStatus>();
    public DbSet<PriorityTicket> PriorityTicket => Set<PriorityTicket>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Users>(entity =>
        {
            entity.HasIndex(user => user.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            entity.Property(user => user.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(user => user.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        builder.Entity<TicketStatus>(entity =>
        {
            entity.ToTable("TicketStatus");
            entity.HasKey(status => status.Id);
            entity.HasIndex(status => status.Name).IsUnique();
            entity.Property(status => status.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(status => status.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        builder.Entity<PriorityTicket>(entity =>
        {
            entity.ToTable("PriorityTicket");
            entity.HasKey(priority => priority.Id);
            entity.HasIndex(priority => priority.Name).IsUnique();
            entity.Property(priority => priority.Name).HasMaxLength(100).IsRequired();
            entity.Property(priority => priority.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(priority => priority.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        builder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets");
            entity.HasKey(ticket => ticket.Id);
            entity.Property(ticket => ticket.TicketNumber).HasMaxLength(20).IsRequired();
            entity.Property(ticket => ticket.Title).HasMaxLength(255).IsRequired();
            entity.Property(ticket => ticket.Description).IsRequired();
            entity.Property(ticket => ticket.CreatedAT).HasDefaultValueSql("GETUTCDATE()");
            entity.HasIndex(ticket => ticket.TicketNumber).IsUnique();
            entity.HasOne(ticket => ticket.Status).WithMany(status => status.Tickets).HasForeignKey(ticket => ticket.StatusId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ticket => ticket.Priority).WithMany(priority => priority.Tickets).HasForeignKey(ticket => ticket.PriorityId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ticket => ticket.CreatedBy).WithMany().HasForeignKey(ticket => ticket.CreatedById).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ticket => ticket.AssignedTo).WithMany().HasForeignKey(ticket => ticket.AssignedToId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ticket => ticket.ResolvedBy).WithMany().HasForeignKey(ticket => ticket.ResolvedById).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ticket => ticket.ClosedBy).WithMany().HasForeignKey(ticket => ticket.ClosedById).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
