using ConsensusService.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConsensusService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<MeasurementEntity> Measurements { get; set; }
        public DbSet<SensorEntity> Sensors { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SensorEntity>().HasKey(s => s.Id);
            modelBuilder.Entity<MeasurementEntity>().HasKey(m => m.Id);
        }
    }
}
