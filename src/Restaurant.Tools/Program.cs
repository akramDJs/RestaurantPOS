using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Restaurant.Data;
using Restaurant.Data.Entities;  // entities: Utilisateur, Produit, Category, Commande, CommandeDetail, Paiement, TableRestaurant, Caisse
using Restaurant.Data.Utils;     // PasswordHelper
using Restaurant.Tools.Commands; // <-- make sure this namespace matches your handlers

class Program
{
    static async Task<int> Main(string[] args)
    {
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration((ctx, cfg) =>
            {
                // Look for appsettings.json in several likely places so running
                // dotnet run --project src/Restaurant.Tools works even when the file
                // exists at the solution root.
                string cwd = Directory.GetCurrentDirectory();
                string? found = null;

                var candidates = new[]
                {
                    Path.Combine(cwd, "appsettings.json"),                // e.g. src/Restaurant.Tools
                    Path.Combine(cwd, "..", "appsettings.json"),          // e.g. src/
                    Path.Combine(cwd, "..", "..", "appsettings.json"),    // solution root
                    Path.Combine(AppContext.BaseDirectory, "appsettings.json")
                };

                foreach (var path in candidates)
                {
                    if (File.Exists(path))
                    {
                        found = path;
                        break;
                    }
                }

                if (found != null)
                {
                    // Add the concrete file path
                    cfg.AddJsonFile(found, optional: false, reloadOnChange: true);
                }
                else
                {
                    // Fall back to default name in current directory (will throw if missing)
                    cfg.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                }
            })
            .ConfigureServices((ctx, services) =>
            {
                var cs = ctx.Configuration.GetConnectionString("DefaultConnection");
                services.AddDbContext<RestaurantContext>(opt => opt.UseSqlServer(cs));
            })
            .Build();

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantContext>();

        if (args.Length > 0)
        {
            var command = args[0].ToLowerInvariant();

            switch (command)
            {
                #region Migration
                case "migrate":
                    Console.WriteLine("Applying migrations (if any)...");
                    await db.Database.MigrateAsync();
                    Console.WriteLine("Migrations applied.");
                    return 0;
                #endregion

                #region User Management
                case "register":
                    {
                        if (args.Length < 3)
                        {
                            Console.WriteLine("Usage: register <username> <password>");
                            return 1;
                        }

                        var username = args[1];
                        var password = args[2];

                        if (await db.Utilisateurs.AnyAsync(u => u.Nom == username))
                        {
                            Console.WriteLine("User already exists!");
                            return 1;
                        }

                        var hashed = PasswordHelper.Hash(password);

                        db.Utilisateurs.Add(new Utilisateur
                        {
                            Nom = username,
                            MotDePasse = hashed,
                            Role = "caissier"
                        });

                        await db.SaveChangesAsync();
                        Console.WriteLine("User registered successfully (role: caissier).");
                        return 0;
                    }

                case "create-user":
                    {
                        if (args.Length < 4)
                        {
                            Console.WriteLine("Usage: create-user <username> <password> <role>");
                            return 1;
                        }
                        var uname = args[1];
                        var pwd = args[2];
                        var role = args[3];

                        if (await db.Utilisateurs.AnyAsync(u => u.Nom == uname))
                        {
                            Console.WriteLine($"User '{uname}' already exists!");
                            return 1;
                        }

                        var hashedPwd = PasswordHelper.Hash(pwd);

                        db.Utilisateurs.Add(new Utilisateur
                        {
                            Nom = uname,
                            MotDePasse = hashedPwd,
                            Role = role
                        });

                        await db.SaveChangesAsync();
                        Console.WriteLine($"User '{uname}' created with role '{role}'.");
                        return 0;
                    }

                case "delete-user":
                    {
                        if (args.Length < 2)
                        {
                            Console.WriteLine("Usage: delete-user <username>");
                            return 1;
                        }
                        var delName = args[1];
                        var delUser = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Nom == delName);
                        if (delUser == null)
                        {
                            Console.WriteLine($"User '{delName}' not found.");
                            return 1;
                        }

                        db.Utilisateurs.Remove(delUser);
                        await db.SaveChangesAsync();
                        Console.WriteLine($"User '{delName}' deleted.");
                        return 0;
                    }

                case "login":
                    {
                        if (args.Length < 3)
                        {
                            Console.WriteLine("Usage: login <username> <password>");
                            return 1;
                        }
                        var loginName = args[1];
                        var loginPwd = args[2];

                        var user = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Nom == loginName);
                        if (user == null || !PasswordHelper.Verify(loginPwd, user.MotDePasse))
                        {
                            Console.WriteLine("Invalid username or password.");
                            return 1;
                        }

                        Console.WriteLine($"Login successful! Welcome {user.Nom} ({user.Role})");
                        return 0;
                    }

                case "list-users":
                    {
                        var users = await db.Utilisateurs.ToListAsync();
                        if (users.Count == 0)
                        {
                            Console.WriteLine("No users found.");
                            return 0;
                        }

                        Console.WriteLine("---- Users ----");
                        foreach (var u in users)
                        {
                            Console.WriteLine($"ID: {u.Id}, Name: {u.Nom}, Role: {u.Role}");
                        }
                        return 0;
                    }
                #endregion

                #region Category Management
                case "add-category":
                    {
                        if (args.Length < 2)
                        {
                            Console.WriteLine("Usage: add-category <name>");
                            return 1;
                        }
                        var categoryName = args[1];
                        db.Categories.Add(new Category { Nom = categoryName });
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Category '{categoryName}' added.");
                        return 0;
                    }

                case "list-categories":
                    {
                        var categories = await db.Categories.ToListAsync();
                        foreach (var c in categories)
                        {
                            Console.WriteLine($"ID: {c.Id}, Name: {c.Nom}");
                        }
                        return 0;
                    }
                #endregion

                #region Product Management
                case "add-product":
                    {
                        if (args.Length < 6)
                        {
                            Console.WriteLine("Usage: add-product <name> <price> <categoryId> <stock> <available(true|false)>");
                            return 1;
                        }
                        var prodName = args[1];
                        if (!decimal.TryParse(args[2], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
                        {
                            Console.WriteLine("Invalid price.");
                            return 1;
                        }
                        if (!int.TryParse(args[3], out int categoryId))
                        {
                            Console.WriteLine("CategoryId must be an integer.");
                            return 1;
                        }
                        if (!int.TryParse(args[4], out int stock))
                        {
                            Console.WriteLine("Stock must be an integer.");
                            return 1;
                        }
                        if (!bool.TryParse(args[5], out bool available))
                        {
                            Console.WriteLine("Available must be true/false.");
                            return 1;
                        }

                        var categoryExists = await db.Categories.AnyAsync(c => c.Id == categoryId);
                        if (!categoryExists)
                        {
                            Console.WriteLine($"Category {categoryId} does not exist.");
                            return 1;
                        }

                        db.Produits.Add(new Produit
                        {
                            Nom = prodName,
                            Prix = price,
                            CategoryId = categoryId,
                            Stock = stock,
                            Disponible = available
                        });
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Product '{prodName}' added.");
                        return 0;
                    }

                case "list-products":
                    {
                        var produits = await db.Produits.Include(p => p.Category).ToListAsync();
                        foreach (var p in produits)
                        {
                            Console.WriteLine($"ID: {p.Id}, Name: {p.Nom}, Price: {p.Prix}, Category: {p.Category?.Nom}, Stock: {p.Stock}, Available: {p.Disponible}");
                        }
                        return 0;
                    }

                case "list-products-category":
                    {
                        if (args.Length < 2 || !int.TryParse(args[1], out int catId))
                        {
                            Console.WriteLine("Usage: list-products-category <categoryId>");
                            return 1;
                        }
                        var produitsByCat = await db.Produits.Include(p => p.Category).Where(p => p.CategoryId == catId).ToListAsync();
                        foreach (var p in produitsByCat)
                        {
                            Console.WriteLine($"ID: {p.Id}, Name: {p.Nom}, Price: {p.Prix}, Stock: {p.Stock}, Available: {p.Disponible}");
                        }
                        return 0;
                    }

                case "update-product":
                    {
                        if (args.Length < 4 || !int.TryParse(args[1], out int updId))
                        {
                            Console.WriteLine("Usage: update-product <id> <price> <stock>");
                            return 1;
                        }
                        var productToUpdate = await db.Produits.FindAsync(updId);
                        if (productToUpdate == null)
                        {
                            Console.WriteLine($"Product {updId} not found.");
                            return 1;
                        }
                        if (!decimal.TryParse(args[2], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal newPrice) || !int.TryParse(args[3], out int newStock))
                        {
                            Console.WriteLine("Invalid values for price/stock.");
                            return 1;
                        }
                        productToUpdate.Prix = newPrice;
                        productToUpdate.Stock = newStock;
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Product {updId} updated.");
                        return 0;
                    }

                case "delete-product":
                    {
                        if (args.Length < 2 || !int.TryParse(args[1], out int delProdId))
                        {
                            Console.WriteLine("Usage: delete-product <id>");
                            return 1;
                        }
                        var productToDelete = await db.Produits.FindAsync(delProdId);
                        if (productToDelete == null)
                        {
                            Console.WriteLine($"Product {delProdId} not found.");
                            return 1;
                        }
                        db.Produits.Remove(productToDelete);
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Product {delProdId} deleted.");
                        return 0;
                    }
                #endregion

                #region Order Management
                case "create-test-order":
                    {
                        if (args.Length < 3)
                        {
                            Console.WriteLine("Usage: create-test-order <userId> <tableNumber>");
                            return 1;
                        }

                        if (!int.TryParse(args[1], out var userIdTest) || !int.TryParse(args[2], out var tableNumberTest))
                        {
                            Console.WriteLine("Invalid args.");
                            return 1;
                        }

                        var firstProduct = await db.Produits.FirstOrDefaultAsync();
                        if (firstProduct == null)
                        {
                            Console.WriteLine("No product available to create test order.");
                            return 1;
                        }

                        var userOrder = await db.Utilisateurs.FindAsync(userIdTest);
                        if (userOrder == null)
                        {
                            Console.WriteLine("User not found.");
                            return 1;
                        }

                        var table = await db.TablesRestaurant.FirstOrDefaultAsync(t => t.Numero == tableNumberTest);
                        if (table == null)
                        {
                            Console.WriteLine($"Table {tableNumberTest} not found.");
                            return 1;
                        }

                        var commande = new Commande
                        {
                            UtilisateurId = userOrder.Id,
                            TableRestaurantId = table.Id,
                            DateCommande = DateTime.UtcNow,
                            CreatedAt = DateTime.UtcNow,
                            CommandeDetails = new List<CommandeDetail>
                            {
                                new CommandeDetail { ProduitId = firstProduct.Id, Quantite = 1, PrixUnitaire = firstProduct.Prix }
                            }
                        };

                        db.Commandes.Add(commande);
                        await db.SaveChangesAsync();

                        Console.WriteLine($"Test order created: ID {commande.Id}");
                        return 0;
                    }

                case "list-orders":
                    {
                        string filter = "open";
                        if (args.Length >= 2) filter = args[1].ToLowerInvariant();

                        IQueryable<Commande> q = db.Commandes
                            .Include(o => o.Utilisateur)
                            .Include(o => o.TableRestaurant)
                            .Include(o => o.CommandeDetails).ThenInclude(d => d.Produit)
                            .OrderBy(o => o.Id);

                        if (filter == "open")
                        {
                            q = q.Where(o => o.Statut == null || (o.Statut != "paid" && o.Statut != "closed"));
                        }
                        else if (filter == "paid")
                        {
                            q = q.Where(o => o.Statut == "paid");
                        }
                        else if (filter == "all")
                        {
                            // nothing
                        }
                        else
                        {
                            Console.WriteLine("Unknown filter for list-orders. Allowed: all | open | paid");
                            return 1;
                        }

                        var orders = await q.ToListAsync();
                        if (!orders.Any())
                        {
                            Console.WriteLine("No orders found for that filter.");
                            return 0;
                        }

                        foreach (var o in orders)
                        {
                            var computedTotal = o.CommandeDetails?.Sum(d => (d.PrixUnitaire) * d.Quantite) ?? 0m;
                            Console.WriteLine($"Order ID: {o.Id}, User: {o.Utilisateur?.Nom}, Table: {o.TableRestaurant?.Numero}, CreatedAt: {o.CreatedAt}, Status: {o.Statut ?? "open"}, Total (computed): {computedTotal}");
                            foreach (var d in o.CommandeDetails)
                            {
                                var unit = d.PrixUnitaire;
                                Console.WriteLine($"  - Product: {d.Produit?.Nom}, Qty: {d.Quantite}, UnitPrice: {unit}, LineTotal: {unit * d.Quantite}");
                            }
                        }
                        return 0;
                    }

                case "delete-order":
                    {
                        if (args.Length < 2 || !int.TryParse(args[1], out int delOrderId))
                        {
                            Console.WriteLine("Usage: delete-order <orderId>");
                            return 1;
                        }
                        var orderToDelete = await db.Commandes
                            .Include(o => o.CommandeDetails)
                            .FirstOrDefaultAsync(o => o.Id == delOrderId);

                        if (orderToDelete == null)
                        {
                            Console.WriteLine($"Order {delOrderId} not found.");
                            return 1;
                        }

                        db.CommandeDetails.RemoveRange(orderToDelete.CommandeDetails);
                        db.Commandes.Remove(orderToDelete);
                        await db.SaveChangesAsync();
                        Console.WriteLine($"Order {delOrderId} deleted.");
                        return 0;
                    }

                // Use the command handlers for create/pay
                case "create-order":
                    {
                        // collapse item args into one comma-separated token if provided as separate args
                        if (args.Length < 4)
                        {
                            Console.WriteLine("Usage: create-order <userId> <tableNumber> <productId:qty> [productId:qty]...");
                            return 1;
                        }

                        // If items were provided as separate args, convert them into "3:1,4:2"
                        string itemsToken = args.Length == 4 ? args[3] : string.Join(",", args.Skip(3));
                        var handlerArgs = new string[] { "create-order", args[1], args[2], itemsToken };

                        var createHandler = new CreateOrderCommandHandler(db);
                        await createHandler.ExecuteAsync(handlerArgs);
                        return 0;
                    }

                case "pay-order":
                    {
                        if (args.Length < 3)
                        {
                            Console.WriteLine("Usage: pay-order <orderId> <method> [terminalId]");
                            return 1;
                        }

                        var payHandler = new PayOrderCommandHandler(db);
                        await payHandler.ExecuteAsync(args);
                        return 0;
                    }
                #endregion

                #region Caisse (shift management)
                case "open-caisse":
                    {
                        // Usage: open-caisse <userId> <startingAmount> [terminalId]
                        if (args.Length < 3)
                        {
                            Console.WriteLine("Usage: open-caisse <userId> <startingAmount> [terminalId]");
                            return 1;
                        }

                        if (!int.TryParse(args[1], out int openUserId))
                        {
                            Console.WriteLine("Invalid user id.");
                            return 1;
                        }

                        if (!decimal.TryParse(args[2], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal startingAmount))
                        {
                            Console.WriteLine("Invalid starting amount.");
                            return 1;
                        }

                        int? terminalId = null;
                        if (args.Length >= 4 && int.TryParse(args[3], out int tid)) terminalId = tid;

                        var openHandler = new OpenCaisseCommandHandler(db);
                        await openHandler.ExecuteAsync(openUserId, startingAmount, terminalId);
                        return 0;
                    }

                case "close-caisse":
                    {
                        // Usage: close-caisse <userId> <closingAmount>
                        if (args.Length < 3)
                        {
                            Console.WriteLine("Usage: close-caisse <userId> <closingAmount>");
                            return 1;
                        }

                        if (!int.TryParse(args[1], out int closeUserId))
                        {
                            Console.WriteLine("Invalid user id.");
                            return 1;
                        }

                        if (!decimal.TryParse(args[2], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal closingAmount))
                        {
                            Console.WriteLine("Invalid closing amount.");
                            return 1;
                        }

                        var closeHandler = new CloseCaisseCommandHandler(db);
                        await closeHandler.ExecuteAsync(closeUserId, closingAmount);
                        return 0;
                    }
                #endregion
                // add-terminal <name> [description]
case "add-terminal":
{
    if (args.Length < 2)
    {
        Console.WriteLine("Usage: add-terminal <name> [description]");
        return 1;
    }

    var name = args[1];
    var desc = args.Length >= 3 ? args[2] : null;

    var addHandler = new AddTerminalCommandHandler(db);
    await addHandler.ExecuteAsync(name, desc);
    return 0;
}

// list-terminals
case "list-terminals":
{
    var listHandler = new ListTerminalsCommandHandler(db);
    await listHandler.ExecuteAsync();
    return 0;
}
case "update-terminal":
{
    if (args.Length < 3 || !int.TryParse(args[1], out int termId))
    {
        Console.WriteLine("Usage: update-terminal <terminalId> \"<newName>\" \"<newDescription>\"");
        return 1;
    }
    string newName = args[2];
    string newDesc = args.Length >= 4 ? args[3] : null;
    var updateHandler = new UpdateTerminalCommandHandler(db);
    await updateHandler.ExecuteAsync(termId, newName, newDesc);
    return 0;
}

case "delete-terminal":
{
    if (args.Length < 2 || !int.TryParse(args[1], out int termId))
    {
        Console.WriteLine("Usage: delete-terminal <terminalId> [--force|-f]");
        return 1;
    }

    bool force = args.Contains("--force") || args.Contains("-f");
    var delHandler = new DeleteTerminalCommandHandler(db);
    await delHandler.ExecuteAsync(termId, force);
    return 0;
}
case "add-printer":
{
    if (args.Length < 2) { Console.WriteLine("Usage: add-printer \"<name>\" \"<description>\" \"<connectionInfo>\" \"<type>\" <enabled>"); return 1; }
    // name is args[1]; optional others...
    var name = args[1];
    var desc = args.Length >= 3 ? args[2] : null;
    var conn = args.Length >= 4 ? args[3] : null;
    var type = args.Length >= 5 ? args[4] : null;
    var enabled = args.Length >= 6 && bool.TryParse(args[5], out var b) ? b : true;
    var addPrinter = new AddPrinterCommandHandler(db);
    await addPrinter.ExecuteAsync(name, desc, conn, type, enabled);
    return 0;
}

case "list-printers":
{
    await new ListPrintersCommandHandler(db).ExecuteAsync();
    return 0;
}

case "update-printer":
{
    var upd = new UpdatePrinterCommandHandler(db);
    await upd.ExecuteAsync(args);
    return 0;
}

case "delete-printer":
{
    if (args.Length < 2 || !int.TryParse(args[1], out int pid)) { Console.WriteLine("Usage: delete-printer <id>"); return 1; }
    await new DeletePrinterCommandHandler(db).ExecuteAsync(pid);
    return 0;
}

case "enqueue-printjob":
{
    // Usage: enqueue-printjob <orderId>
    if (args.Length < 2 || !int.TryParse(args[1], out int orderId))
    {
        Console.WriteLine("Usage: enqueue-printjob <orderId>");
        return 1;
    }

    var enq = new EnqueueOrderPrintCommandHandler(db);
    await enq.ExecuteAsync(orderId);
    return 0;
}

case "run-print-worker":
{
    var cts = new System.Threading.CancellationTokenSource();
    Console.CancelKeyPress += (s, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    var worker = new RunPrintWorkerCommandHandler(db);
    await worker.ExecuteAsync(cts.Token);
    return 0;
}

case "enqueue-order-print":
{
    // Usage: enqueue-order-print <orderId>
    if (args.Length < 2 || !int.TryParse(args[1], out int orderId))
    {
        Console.WriteLine("Usage: enqueue-order-print <orderId>");
        return 1;
    }

    var enqueueHandler = new EnqueueOrderPrintCommandHandler(db);
    await enqueueHandler.ExecuteAsync(orderId);
    return 0;
}




case "test-print":
{
    var t = new TestPrintCommandHandler(db);
    await t.ExecuteAsync(args);
    return 0;
}

case "best-sellers":
{
    // Pass full args array to handler (handler will parse)
    var handler = new BestSellersReportCommandHandler(db);
    await handler.ExecuteAsync(args);
    return 0;
}




                #region Seed DB helper
                case "seed-db":
                    {
                        var options = new DbContextOptionsBuilder<RestaurantContext>()
                            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=RestaurantPOS;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True")
                            .Options;

                        using var context = new RestaurantContext(options);
                        context.Database.EnsureCreated();

                        if (!context.Utilisateurs.Any(u => u.Role == "admin"))
                        {
                            var admin = new Utilisateur
                            {
                                Nom = "Admin",
                                Role = "admin",
                                MotDePasse = PasswordHelper.Hash("admin123")
                            };
                            context.Utilisateurs.Add(admin);
                            Console.WriteLine("Admin user created (login: Admin / password: admin123).");
                        }

                        if (!context.Categories.Any())
                        {
                            var boissons = new Category { Nom = "Boissons" };
                            var plats = new Category { Nom = "Plats" };

                            context.Categories.AddRange(boissons, plats);
                            context.SaveChanges();

                            var coca = new Produit { Nom = "Coca-Cola 33cl", Prix = 150, Stock = 100, Disponible = true, CategoryId = boissons.Id };
                            var pizza = new Produit { Nom = "Pizza Margherita", Prix = 800, Stock = 50, Disponible = true, CategoryId = plats.Id };

                            context.Produits.AddRange(coca, pizza);
                            Console.WriteLine("Sample products created.");
                        }

                        if (!context.TablesRestaurant.Any())
                        {
                            for (int i = 1; i <= 5; i++)
                            {
                                context.TablesRestaurant.Add(new TableRestaurant { Numero = i, Statut = "libre" });
                            }
                            Console.WriteLine("5 restaurant tables created.");
                        }

                        context.SaveChanges();
                        Console.WriteLine("Database seeded successfully.");
                        return 0;
                    }
                #endregion

                default:
                    Console.WriteLine("Unknown command. Available: migrate | register | create-user | delete-user | login | list-users | add-category | list-categories | add-product | list-products | list-products-category | update-product | delete-product | create-order | create-test-order | list-orders | pay-order | delete-order | open-caisse | close-caisse | seed-db");
                    return 1;
            }
        }

        Console.WriteLine("No command given. Use migrate | register | create-user | delete-user | login | list-users | add-category | list-categories | add-product | list-products | list-products-category | update-product | delete-product | create-order | create-test-order | list-orders | pay-order | delete-order | open-caisse | close-caisse | seed-db");
        return 0;
    }
}
