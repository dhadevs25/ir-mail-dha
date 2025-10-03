using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.IrenderData;

namespace IrMailSystem.Shared;

public class IrenderDataContext : DbContext
{
    public IrenderDataContext(DbContextOptions<IrenderDataContext> options) : base(options) { }

    public DbSet<IrenderUser> Users { get; set; }
    public DbSet<UserClassifyRel> UserClassifyRels { get; set; }
    public DbSet<UserTagClassify> UserTagClassifies { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure composite primary key for UserClassifyRel
        modelBuilder.Entity<UserClassifyRel>()
            .HasKey(x => new { x.UserId, x.ClassifyId });

        // Configure relationships
        modelBuilder.Entity<UserClassifyRel>()
            .HasOne(x => x.User)
            .WithMany(x => x.UserClassifyRels)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserClassifyRel>()
            .HasOne(x => x.Classify)
            .WithMany(x => x.UserClassifyRels)
            .HasForeignKey(x => x.ClassifyId)
            .OnDelete(DeleteBehavior.Cascade);

        base.OnModelCreating(modelBuilder);
    }
}
