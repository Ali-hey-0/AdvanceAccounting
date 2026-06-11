namespace AdvancedAccounting.Modules.Core.Services;

public static class LocalDatabasePaths
{
    public const string DatabaseFileName = "advanced-accounting.db3";

    public static string DatabasePath => Path.Combine(
        FileSystem.AppDataDirectory,
        DatabaseFileName);
}
