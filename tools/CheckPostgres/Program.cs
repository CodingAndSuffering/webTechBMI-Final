using System;
using System.IO;
using System.Text.Json;
using Npgsql;

// find appsettings.json by walking up from current directory
string? configPath = null;
var dir = new DirectoryInfo(Environment.CurrentDirectory);
while (dir != null)
{
    var candidate = Path.Combine(dir.FullName, "appsettings.json");
    if (File.Exists(candidate))
    {
        configPath = candidate;
        break;
    }
    dir = dir.Parent;
}

if (configPath == null)
{
    Console.WriteLine("ERROR: appsettings.json not found.");
    return 1;
}

using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
var conn = doc.RootElement.GetProperty("ConnectionStrings").GetProperty("DefaultConnection").GetString();
if (string.IsNullOrEmpty(conn))
{
    Console.WriteLine("ERROR: DefaultConnection not found in appsettings.json");
    return 1;
}

Console.WriteLine($"Connection string: {conn}");

try
{
    // parse database name
    var builder = new NpgsqlConnectionStringBuilder(conn);
    var targetDb = builder.Database;

    // try connect to target DB
    Console.WriteLine($"Attempting connection to database '{targetDb}'...");
    using (var connTarget = new NpgsqlConnection(conn))
    {
        connTarget.Open();
        Console.WriteLine("Connected to target database.");
        // check for Users table
        using var cmd = connTarget.CreateCommand();
        cmd.CommandText = "SELECT to_regclass('public.\"Users\"')::text";
        var exists = cmd.ExecuteScalar() as string;
        Console.WriteLine(string.IsNullOrEmpty(exists) ? "Users table: NOT FOUND" : "Users table: FOUND");
        return 0;
    }
}
    catch (NpgsqlException ex)
    {
        Console.WriteLine("Connection to target DB failed: " + ex.ToString());
    // try connecting to 'postgres' to create DB
    try
    {
        var builder = new NpgsqlConnectionStringBuilder(conn);
        var targetDb = builder.Database;
        builder.Database = "postgres";
        Console.WriteLine("Attempting connection to 'postgres' database to create target DB...");
        using var admin = new NpgsqlConnection(builder.ConnectionString);
        admin.Open();
        Console.WriteLine("Connected to postgres DB.");
        using var check = admin.CreateCommand();
        check.CommandText = $"SELECT 1 FROM pg_database WHERE datname = '{targetDb}'";
        var exists = check.ExecuteScalar();
        if (exists == null)
        {
            Console.WriteLine($"Database '{targetDb}' does not exist — creating...");
            using var create = admin.CreateCommand();
            create.CommandText = $"CREATE DATABASE \"{targetDb}\"";
            create.ExecuteNonQuery();
            Console.WriteLine("Database created.");
        }
        else
        {
            Console.WriteLine($"Database '{targetDb}' already exists.");
        }

        // attempt dotnet ef database update is separate; just report success
        return 0;
    }
    catch (Exception e2)
    {
        Console.WriteLine("Failed to connect to postgres or create DB: " + e2.ToString());
        return 2;
    }
}
    catch (Exception ex)
    {
        Console.WriteLine("Unexpected error: " + ex.ToString());
        return 3;
    }
