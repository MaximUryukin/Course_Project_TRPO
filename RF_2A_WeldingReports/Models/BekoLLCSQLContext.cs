using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using System.Configuration;

#nullable disable

namespace RF_2A_WeldingReports.Models
{
    public partial class BekoLLCSQLContext : DbContext
    {
        public BekoLLCSQLContext()
        {
        }

        public BekoLLCSQLContext(DbContextOptions<BekoLLCSQLContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Fixedbarcode> Fixedbarcodes { get; set; }
        public virtual DbSet<OperatorLogin> OperatorLogins { get; set; }
        public virtual DbSet<Repair> Repairs { get; set; }

        public virtual DbSet<Product> Products { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                //#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see http://go.microsoft.com/fwlink/?LinkId=723263.
                //                optionsBuilder.UseSqlServer("Data Source=brkirsqldb1;Initial Catalog=BekoLLCSQL;Persist Security Info=True;User ID=app_WebWeldingReports;Password=Welding2021Pass");
                
                //string connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["BloggingDatabase"].ConnectionString
                //optionsBuilder.UseSqlServer();
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("Relational:Collation", "Turkish_CI_AS");

            modelBuilder.Entity<Fixedbarcode>(entity =>
            {
                entity.HasKey(e => new { e.Product, e.Serial, e.Location, e.Time })
                    .HasName("aaaaaFIXEDBARCODE_PK")
                    .IsClustered(false);

                entity.ToTable("FIXEDBARCODE");

                entity.HasIndex(e => new { e.Location, e.Time, e.Backup }, "IX_LocTImBack");

                entity.Property(e => e.Product)
                    .HasMaxLength(10)
                    .HasColumnName("PRODUCT");

                entity.Property(e => e.Serial)
                    .HasMaxLength(12)
                    .HasColumnName("SERIAL");

                entity.Property(e => e.Location).HasColumnName("LOCATION");

                entity.Property(e => e.Time)
                    .HasColumnType("datetime")
                    .HasColumnName("TIME");

                entity.Property(e => e.Backup)
                    .HasMaxLength(1)
                    .HasColumnName("BACKUP");
            });

            modelBuilder.Entity<OperatorLogin>(entity =>
            {
                entity.ToTable("OPERATOR_LOGIN");

                entity.Property(e => e.Id).HasColumnName("ID");

                entity.Property(e => e.Line).HasColumnName("LINE");

                entity.Property(e => e.LoginTime)
                    .HasColumnType("datetime")
                    .HasColumnName("LOGIN_TIME");

                entity.Property(e => e.LogoutTime)
                    .HasColumnType("datetime")
                    .HasColumnName("LOGOUT_TIME");

                entity.Property(e => e.OperatorId)
                    .IsRequired()
                    .HasMaxLength(10)
                    .HasColumnName("OPERATOR_ID");

                entity.Property(e => e.Station).HasColumnName("STATION");

                entity.Property(e => e.WeldingPoints)
                    .HasMaxLength(100)
                    .HasColumnName("WELDING_POINTS");
            });

            modelBuilder.Entity<Repair>(entity =>
            {
                entity.HasNoKey();

                entity.ToTable("REPAIR");

                entity.HasIndex(e => new { e.Product, e.Serial, e.St, e.Tcode, e.Rcode }, "IX_REPAIR");

                entity.Property(e => e.Backup)
                    .HasMaxLength(1)
                    .HasColumnName("BACKUP");

                entity.Property(e => e.Count).HasColumnName("COUNT");

                entity.Property(e => e.InsertTime)
                    .HasColumnType("datetime")
                    .HasColumnName("INSERT_TIME");

                entity.Property(e => e.Line).HasColumnName("LINE");

                entity.Property(e => e.Product)
                    .IsRequired()
                    .HasMaxLength(10)
                    .HasColumnName("PRODUCT");

                entity.Property(e => e.Rcode)
                    .IsRequired()
                    .HasMaxLength(4)
                    .HasColumnName("RCODE");

                entity.Property(e => e.Rejectst).HasColumnName("REJECTST");

                entity.Property(e => e.Rid)
                    .HasMaxLength(12)
                    .HasColumnName("RID");

                entity.Property(e => e.Rtime)
                    .HasColumnType("datetime")
                    .HasColumnName("RTIME");

                entity.Property(e => e.Serial)
                    .IsRequired()
                    .HasMaxLength(12)
                    .HasColumnName("SERIAL");

                entity.Property(e => e.St).HasColumnName("ST");

                entity.Property(e => e.Tcode)
                    .IsRequired()
                    .HasMaxLength(4)
                    .HasColumnName("TCODE");
            });

            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasKey(e => e.Product1)
                    .HasName("aaaaaPRODUCT_PK")
                    .IsClustered(false);

                entity.ToTable("PRODUCT");

                entity.Property(e => e.Product1)
                    .HasMaxLength(10)
                    .HasColumnName("PRODUCT");

                entity.Property(e => e.Capacity).HasColumnName("CAPACITY");

                entity.Property(e => e.Color)
                    .HasMaxLength(50)
                    .HasColumnName("COLOR");

                entity.Property(e => e.Componentmodel)
                    .HasMaxLength(20)
                    .HasColumnName("COMPONENTMODEL");

                entity.Property(e => e.Custproduct)
                    .HasMaxLength(10)
                    .HasColumnName("CUSTPRODUCT");

                entity.Property(e => e.Ean)
                    .HasMaxLength(13)
                    .HasColumnName("EAN");

                entity.Property(e => e.Eanr)
                    .HasMaxLength(20)
                    .HasColumnName("EANR");

                entity.Property(e => e.Lighting)
                    .HasMaxLength(20)
                    .HasColumnName("LIGHTING");

                entity.Property(e => e.Model)
                    .HasMaxLength(7)
                    .HasColumnName("MODEL");

                entity.Property(e => e.Productname)
                    .HasMaxLength(45)
                    .HasColumnName("PRODUCTNAME");

                entity.Property(e => e.Producttype)
                    .HasMaxLength(20)
                    .HasColumnName("PRODUCTTYPE")
                    .IsFixedLength(true);

                entity.Property(e => e.Shortname)
                    .HasMaxLength(20)
                    .HasColumnName("SHORTNAME");

                entity.Property(e => e.Version)
                    .HasMaxLength(20)
                    .HasColumnName("VERSION");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}
