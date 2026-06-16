using Microsoft.EntityFrameworkCore;

namespace AMApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
