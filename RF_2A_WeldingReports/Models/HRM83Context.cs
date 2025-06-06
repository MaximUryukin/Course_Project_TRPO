using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

#nullable disable

namespace RF_2A_WeldingReports.Models
{
    public partial class HRM83Context : DbContext
    {
        public HRM83Context()
        {
        }

        public HRM83Context(DbContextOptions<HRM83Context> options)
            : base(options)
        {
        }

        public virtual DbSet<TransportEmpl> TransportEmpls { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
//#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see http://go.microsoft.com/fwlink/?LinkId=723263.
//                optionsBuilder.UseSqlServer("Data Source=BRKIR164V;database=HRM83;uid=transport;pwd=transport12345;Application Name=WebWeldingReports");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("Relational:Collation", "Cyrillic_General_CI_AS");

            modelBuilder.Entity<TransportEmpl>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("Transport_EMPL");

                entity.Property(e => e.CostCenter)
                    .HasMaxLength(1024)
                    .HasColumnName("Cost_Center");

                entity.Property(e => e.DismissDate)
                    .HasPrecision(0)
                    .HasColumnName("Dismiss_date");

                entity.Property(e => e.Dismissed)
                    .IsRequired()
                    .HasMaxLength(1);

                entity.Property(e => e.Fio)
                    .HasMaxLength(100)
                    .HasColumnName("FIO");

                entity.Property(e => e.HiringDate)
                    .HasPrecision(0)
                    .HasColumnName("Hiring_date");

                entity.Property(e => e.PNo)
                    .HasMaxLength(10)
                    .HasColumnName("P_NO");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}
