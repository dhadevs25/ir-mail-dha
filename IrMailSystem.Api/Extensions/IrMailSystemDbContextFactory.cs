using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using IrMailSystem.Shared;
using System.IO;

namespace IrMailSystem.Api.Extensions
{
    public class IrMailSystemDbContextFactory : IDesignTimeDbContextFactory<IrMailSystemDbContext>
    {
        public IrMailSystemDbContext CreateDbContext(string[] args)
        {
            // Đọc appsettings.json của API
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection");

            var optionsBuilder = new DbContextOptionsBuilder<IrMailSystemDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new IrMailSystemDbContext(optionsBuilder.Options);
        }
    }
}
