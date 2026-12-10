using System;
using Microsoft.Data.Sqlite;
using AlterEgo.Data;

namespace AlterEgo.Services;

public sealed record DashboardStats(
    long Characters,
    long Favorites,
    long Conversations,
    long Messages,
    long Memories,
    long TodayMessages);

public static class DashboardService
{
    public static DashboardStats Load()
    {
        AppPaths.Initialize();

        using var db = new SqliteConnection(
            new SqliteConnectionStringBuilder
            {
                DataSource = AppPaths.Database,
                Mode = SqliteOpenMode.ReadOnly
            }.ToString());

        db.Open();

        long Count(string sql)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            return Convert.ToInt64(cmd.ExecuteScalar());
        }

        return new DashboardStats(
            Count("SELECT COUNT(*) FROM Characters"),
            Count("SELECT COUNT(*) FROM Favorites"),
            Count("SELECT COUNT(*) FROM Conversations"),
            Count("SELECT COUNT(*) FROM Messages"),
            Count("SELECT COUNT(*) FROM CharacterMemories"),
            Count("""
                SELECT COUNT(*) FROM Messages
                WHERE date(CreatedAt, 'localtime')
                    = date('now', 'localtime')
                """));
    }
}