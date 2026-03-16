namespace LunaNote.Database
{
    public static class DatabaseOptions
    {
        private const string DefaultConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=LunaNoteDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True";

        public static string ConnectionString =>
            Environment.GetEnvironmentVariable("LUNANOTE_SQLSERVER_CONNECTION") ?? DefaultConnectionString;
    }
}
