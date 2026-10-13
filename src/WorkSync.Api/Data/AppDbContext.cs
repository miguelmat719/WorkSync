using Microsoft.EntityFrameworkCore;

namespace WorkSync.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<WorkOrderEntity> WorkOrders => Set<WorkOrderEntity>();
}