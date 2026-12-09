using JimBook.Models;
using Microsoft.EntityFrameworkCore;

namespace JimBook.Contexts;

public class JimBookContext(DbContextOptions<JimBookContext> options) : DbContext(options)
{
    public DbSet<Post> Posts => Set<Post>();
}
