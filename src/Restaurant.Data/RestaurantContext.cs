using System;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data.Entities;
using Restaurant.Data.Utils;

namespace Restaurant.Data
{
    public class RestaurantContext : DbContext
    {
        public RestaurantContext(DbContextOptions<RestaurantContext> options) : base(options) { }

        // ---- DBSets ----
        public DbSet<Utilisateur> Utilisateurs { get; set; }
        public DbSet<Produit> Produits { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<TableRestaurant> TablesRestaurant { get; set; }
        public DbSet<Commande> Commandes { get; set; }
        public DbSet<CommandeDetail> CommandeDetails { get; set; }
        public DbSet<Paiement> Paiements { get; set; }
        public DbSet<Caisse> Caisses { get; set; }
        public DbSet<Terminal> Terminals { get; set; }
        public DbSet<Printer> Printers { get; set; }       // <-- printers
        public DbSet<PrintJob> PrintJobs { get; set; } 
          public DbSet<PrinterRoute> PrinterRoutes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---- UTILISATEUR ----
            modelBuilder.Entity<Utilisateur>()
                .HasIndex(u => u.Nom)
                .IsUnique();

            // ---- COMMANDES ----
            modelBuilder.Entity<Commande>()
                .HasOne(c => c.TableRestaurant)
                .WithMany(t => t.Commandes)
                .HasForeignKey(c => c.TableRestaurantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Commande>()
                .HasOne(c => c.Utilisateur)
                .WithMany(u => u.Commandes)
                .HasForeignKey(c => c.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Commande>()
                .HasMany(c => c.CommandeDetails)
                .WithOne(cd => cd.Commande)
                .HasForeignKey(cd => cd.CommandeId);

            // ---- PRODUITS ----
            modelBuilder.Entity<Produit>()
                .HasMany(p => p.CommandeDetails)
                .WithOne(cd => cd.Produit)
                .HasForeignKey(cd => cd.ProduitId);

            // ---- PAIEMENTS ----
            modelBuilder.Entity<Paiement>()
                .HasOne(p => p.Commande)
                .WithMany(c => c.Paiements)
                .HasForeignKey(p => p.CommandeId)
                .OnDelete(DeleteBehavior.Cascade);

            // decimal precision
            modelBuilder.Entity<Produit>().Property(p => p.Prix).HasPrecision(18, 2);
            modelBuilder.Entity<Paiement>().Property(p => p.Montant).HasPrecision(18, 2);

            // ---- CAISSE precision and relationships ----
            modelBuilder.Entity<Caisse>().Property(c => c.Ouverture).HasPrecision(18, 2);
            modelBuilder.Entity<Caisse>().Property(c => c.Fermeture).HasPrecision(18, 2);
            modelBuilder.Entity<Caisse>().Property(c => c.Revenu).HasPrecision(18, 2);
            modelBuilder.Entity<Caisse>().Property(c => c.Ecart).HasPrecision(18, 2);

            modelBuilder.Entity<Caisse>()
                .HasOne(c => c.Utilisateur)
                .WithMany()
                .HasForeignKey(c => c.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Caisse>()
                .HasOne(c => c.ClosedByUtilisateur)
                .WithMany()
                .HasForeignKey(c => c.ClosedByUtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Caisse>()
                .HasOne(c => c.Terminal)
                .WithMany(t => t.Caisses)
                .HasForeignKey(c => c.TerminalId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---- TERMINAL ----
            modelBuilder.Entity<Terminal>()
                .Property(t => t.Nom)
                .IsRequired()
                .HasMaxLength(200);

            // ---- PRINTERS ----
            modelBuilder.Entity<Printer>()
                .Property(p => p.Nom)
                .IsRequired()
                .HasMaxLength(200);

            modelBuilder.Entity<Printer>()
                .Property(p => p.ConnectionInfo)
                .HasMaxLength(1000);
                modelBuilder.Entity<Printer>(b =>
    {
        b.Property(p => p.Nom).IsRequired().HasMaxLength(200);
        b.Property(p => p.ConnectionInfo).HasMaxLength(500);
        b.Property(p => p.Template).HasMaxLength(2000);
    });

            // ---- PRINTJOBS ----
            modelBuilder.Entity<PrintJob>()
                .Property(j => j.Payload)
                .IsRequired()
                .HasMaxLength(4000); // adjust as needed

            modelBuilder.Entity<PrintJob>()
                .Property(j => j.Status)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("queued");

            modelBuilder.Entity<PrintJob>()
                .HasOne(j => j.Printer)
                .WithMany(p => p.PrintJobs)
                .HasForeignKey(j => j.PrinterId)
                .OnDelete(DeleteBehavior.Restrict); // do not cascade-delete printer -> jobs

            // If PrintJob may reference a Commande, keep it nullable and set Null on delete
            modelBuilder.Entity<PrintJob>()
                .HasOne<Commande>()
                .WithMany()
                .HasForeignKey(j => j.CommandeId)
                .OnDelete(DeleteBehavior.SetNull);

            // Indexes for lookup
            modelBuilder.Entity<PrintJob>()
                .HasIndex(j => j.Status);

            modelBuilder.Entity<PrintJob>()
                .HasIndex(j => j.CreatedAt);
                 modelBuilder.Entity<PrintJob>(b =>
    {
        b.Property(p => p.Payload).IsRequired();
        b.Property(p => p.Status).IsRequired().HasMaxLength(50);
        b.Property(p => p.ErrorMessage).HasMaxLength(2000);

        // Unique index for idempotency (allow nulls)
        b.HasIndex(p => p.UniqueKey).IsUnique().HasFilter("[UniqueKey] IS NOT NULL");

        // relation
        b.HasOne(p => p.Printer).WithMany(pn => pn.PrintJobs).HasForeignKey(p => p.PrinterId).OnDelete(DeleteBehavior.Restrict);
    });
 // ------------------- PrinterRoute -------------------
    modelBuilder.Entity<PrinterRoute>(b =>
    {
        b.HasOne(r => r.Printer).WithMany().HasForeignKey(r => r.PrinterId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(r => new { r.IsProductRule, r.ProductId, r.CategoryId });
    });
            // ---- SEED DATA (existing) ----
            var seedDate = new DateTime(2025, 01, 01, 0, 0, 0, DateTimeKind.Utc);
            string hashedAdminPass = PasswordHelper.HashPassword("adminpass");

            modelBuilder.Entity<Utilisateur>().HasData(
                new Utilisateur
                {
                    Id = 1,
                    Nom = "Admin",
                    MotDePasse = hashedAdminPass,
                    Role = "admin",
                    CreatedAt = seedDate
                }
            );

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Nom = "Pizzas", Description = "Toutes les pizzas" },
                new Category { Id = 2, Nom = "Boissons", Description = "Sodas, jus, eau" },
                new Category { Id = 3, Nom = "Desserts", Description = "Desserts & douceurs" }
            );

            modelBuilder.Entity<Produit>().HasData(
                new Produit { Id = 1, Nom = "Pizza Margherita", Prix = 700.00m, CategoryId = 1, Stock = 10, Disponible = true },
                new Produit { Id = 2, Nom = "Pizza 4 Fromages", Prix = 850.00m, CategoryId = 1, Stock = 8, Disponible = true },
                new Produit { Id = 3, Nom = "Coca-Cola 33cl", Prix = 150.00m, CategoryId = 2, Stock = 30, Disponible = true }
            );

            modelBuilder.Entity<TableRestaurant>().HasData(
                new TableRestaurant { Id = 1, Numero = 1, Statut = "libre" },
                new TableRestaurant { Id = 2, Numero = 2, Statut = "libre" },
                new TableRestaurant { Id = 3, Numero = 3, Statut = "libre" },
                new TableRestaurant { Id = 4, Numero = 4, Statut = "libre" },
                new TableRestaurant { Id = 5, Numero = 5, Statut = "libre" }
            );
        }
    }
}
