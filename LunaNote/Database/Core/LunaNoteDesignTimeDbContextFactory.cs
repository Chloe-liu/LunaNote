using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LunaNote.Database
{
    public class LunaNoteDesignTimeDbContextFactory : IDesignTimeDbContextFactory<LunaNoteDbContext>
    {
        public LunaNoteDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<LunaNoteDbContext>();
            optionsBuilder.UseSqlServer(DatabaseOptions.ConnectionString);
            return new LunaNoteDbContext(optionsBuilder.Options);
        }
    }
}
