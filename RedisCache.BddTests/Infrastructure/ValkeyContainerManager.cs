namespace R3Polska.Cache.Redis.BddTests.Infrastructure;

internal static class ValkeyContainerManager
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("VALKEY_ENDPOINT") ?? "localhost:6379";
}
