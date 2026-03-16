using Microsoft.EntityFrameworkCore;

namespace LunaNote.Database
{
    public interface ILunaNoteDbContextFactory
    {
        LunaNoteDbContext CreateDbContext();
    }

    public sealed class LunaNoteDbContextFactory : ILunaNoteDbContextFactory
    {
        private readonly DbContextOptions<LunaNoteDbContext> _options;

        public LunaNoteDbContextFactory(string connectionString)
        {
            var optionsBuilder = new DbContextOptionsBuilder<LunaNoteDbContext>();
            optionsBuilder.UseSqlServer(connectionString);
            _options = optionsBuilder.Options;
        }

        public LunaNoteDbContext CreateDbContext()
        {
            return new LunaNoteDbContext(_options);
        }
    }
}