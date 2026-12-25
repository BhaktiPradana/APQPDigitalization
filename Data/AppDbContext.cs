using APQPDashboard.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Data;
using System.Reflection.Emit;

namespace APQPDashboard.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<APQPProject> APQPProjects { get; set; }
        public DbSet<APQPSection> APQPSections { get; set; }
        public DbSet<ApprovalRequest> ApprovalRequests { get; set; }
        public DbSet<PhaseApproval> PhaseApprovals { get; set; }
        public DbSet<Phase1_VoiceOfCustomer> Phase1_VoiceOfCustomers { get; set; }
        public DbSet<Phase1_BuildSchedule> Phase1_BuildSchedules { get; set; }
        public DbSet<Phase1_ShipmentSchedule> Phase1_ShipmentSchedules { get; set; }
        public DbSet<Phase1_Assumption> Phase1_Assumptions { get; set; }
        public DbSet<Phase1_ItemRemark> Phase1_ItemRemarks { get; set; }
        public DbSet<Phase1_Conclusion> Phase1_Conclusions { get; set; }
        public DbSet<Phase2_Conclusion> Phase2_Conclusions { get; set; }
        public DbSet<Phase3_BuildDetail> Phase3_BuildDetails { get; set; }
        public DbSet<Phase3_BuildStage> Phase3_BuildStages { get; set; }
        public DbSet<Phase3_Shipment> Phase3_Shipments { get; set; }
        public DbSet<Phase3_Conclusion> Phase3_Conclusions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId);
            modelBuilder.Entity<ApprovalRequest>()
                .HasOne(ar => ar.Section)
                .WithMany(s => s.ApprovalRequests)
                .HasForeignKey(ar => ar.SectionId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ApprovalRequest>()
                .HasOne(ar => ar.RequestorUser)
                .WithMany()
                .HasForeignKey(ar => ar.RequestorUserId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ApprovalRequest>()
                .HasOne(ar => ar.ApproverUser)
                .WithMany()
                .HasForeignKey(ar => ar.ApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<APQPProject>()
                .HasOne(p => p.Customer)
                .WithMany()
                .HasForeignKey(p => p.CustomerId);
            modelBuilder.Entity<APQPProject>()
                .HasOne(p => p.Phase1_VoiceOfCustomer)
                .WithOne(v => v.Project)
                .HasForeignKey<Phase1_VoiceOfCustomer>(v => v.ProjectId);
            modelBuilder.Entity<APQPProject>()
                .HasOne(p => p.Phase1_Conclusion)
                .WithOne(c => c.Project)
                .HasForeignKey<Phase1_Conclusion>(c => c.ProjectId);
            modelBuilder.Entity<APQPProject>()
                .HasMany(p => p.Phase1_Assumptions)
                .WithOne(a => a.Project)
                .HasForeignKey(a => a.ProjectId);
            modelBuilder.Entity<APQPProject>()
                .HasMany(p => p.Phase1_ItemRemarks)
                .WithOne(i => i.Project)
                .HasForeignKey(i => i.ProjectId);
            modelBuilder.Entity<Phase1_VoiceOfCustomer>()
                .HasMany(v => v.BuildSchedules)
                .WithOne(b => b.VoiceOfCustomer)
                .HasForeignKey(b => b.VoiceOfCustomerId);

            modelBuilder.Entity<Phase1_VoiceOfCustomer>()
                .HasMany(v => v.ShipmentSchedules)
                .WithOne(s => s.VoiceOfCustomer)
                .HasForeignKey(s => s.VoiceOfCustomerId);
            modelBuilder.Entity<APQPProject>()
                .HasOne(p => p.Phase2_Conclusion)
                .WithOne(c => c.Project)
                .HasForeignKey<Phase2_Conclusion>(c => c.ProjectId);
            modelBuilder.Entity<APQPProject>()
                .HasOne(p => p.Phase3_BuildDetail)
                .WithOne(b => b.Project)
                .HasForeignKey<Phase3_BuildDetail>(b => b.ProjectId);
            modelBuilder.Entity<APQPProject>()
                .HasOne(p => p.Phase3_Conclusion)
                .WithOne(c => c.Project)
                .HasForeignKey<Phase3_Conclusion>(c => c.ProjectId);
            modelBuilder.Entity<Phase3_BuildDetail>()
                .HasMany(b => b.BuildStages)
                .WithOne(s => s.BuildDetail)
                .HasForeignKey(s => s.BuildDetailId);
            modelBuilder.Entity<Phase3_BuildDetail>()
                .HasMany(b => b.Shipments)
                .WithOne(s => s.BuildDetail)
                .HasForeignKey(s => s.BuildDetailId);
            modelBuilder.Entity<PhaseApproval>()
                .HasOne(pa => pa.Project)
                .WithMany(p => p.PhaseApprovals)
                .HasForeignKey(pa => pa.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<PhaseApproval>()
                .HasOne(pa => pa.ApproverUser)
                .WithMany()
                .HasForeignKey(pa => pa.ApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
