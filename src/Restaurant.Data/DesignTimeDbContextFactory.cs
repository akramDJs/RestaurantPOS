using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace Restaurant.Data
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<RestaurantContext>
    {
        public RestaurantContext CreateDbContext(string[] args)
        {
            // Start with base path = current project (Restaurant.Tools) folder
            string basePath = Directory.GetCurrentDirectory();

            // Look for appsettings.json in multiple places
            string[] possiblePaths = new[]
            {
                Path.Combine(basePath, "appsettings.json"),              // Restaurant.Tools
                Path.Combine(basePath, "..", "appsettings.json"),        // src/
                Path.Combine(basePath, "..", "..", "appsettings.json")   // solution root
            };

            IConfigurationRoot config = null;

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    config = new ConfigurationBuilder()
                        .SetBasePath(Path.GetDirectoryName(path)!)
                        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                        .Build();
                    break;
                }
            }

            if (config == null)
                throw new FileNotFoundException("appsettings.json not found in expected locations.");

            var connectionString = config.GetConnectionString("DefaultConnection");

            var optionsBuilder = new DbContextOptionsBuilder<RestaurantContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new RestaurantContext(optionsBuilder.Options);
        }
    }
}
