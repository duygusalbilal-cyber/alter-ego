using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using AlterEgo.Data;

namespace AlterEgo.Services;

public sealed record StoredMemory(
    string Id,
    string Content,
    string CreatedAt);

public sealed class MemoryService
{
    private SqliteConnection Open()
    {
        AppPaths.Initialize();

        var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder
            {
                DataSource = AppPaths.Database,
                ForeignKeys = true
            }.ToString());

        connection.Open();
        return connection;
    }

    public List<StoredMemory> List(string characterId)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();

        cmd.CommandText = """
            SELECT Id, Content, CreatedAt
            FROM CharacterMemories
            WHERE CharacterId = $character
            ORDER BY CreatedAt DESC
            """;

        cmd.Parameters.AddWithValue(
            "$character", characterId);

        using var reader = cmd.ExecuteReader();

        var result = new List<StoredMemory>();

        while (reader.Read())
        {
            result.Add(new StoredMemory(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2)));
        }

        return result;
    }

    private static string Validate(string content)
    {
        content = content.Trim();

        if (content.Length == 0 || content.Length > 4000)
            throw new ArgumentException(
                "Hafiza 1-4000 karakter olmalidir.");

        return content;
    }

    public void Add(
        string characterId,
        string content,
        bool consent)
    {
        if (!consent)
            throw new InvalidOperationException(
                "Kullanici onayi gerekli.");

        content = Validate(content);

        using var db = Open();
        using var cmd = db.CreateCommand();

        cmd.CommandText = """
            INSERT INTO CharacterMemories
                (Id, CharacterId, Content, CreatedAt)
            VALUES
                ($id, $character, $content, $created)
            """;

        cmd.Parameters.AddWithValue(
            "$id", Guid.NewGuid().ToString());

        cmd.Parameters.AddWithValue(
            "$character", characterId);

        cmd.Parameters.AddWithValue(
            "$content", content);

        cmd.Parameters.AddWithValue(
            "$created", DateTime.UtcNow.ToString("O"));

        cmd.ExecuteNonQuery();
    }

    public void Update(
        string characterId,
        string id,
        string content,
        bool consent)
    {
        if (!consent)
            throw new InvalidOperationException(
                "Kullanici onayi gerekli.");

        content = Validate(content);

        using var db = Open();
        using var cmd = db.CreateCommand();

        cmd.CommandText = """
            UPDATE CharacterMemories
            SET Content = $content
            WHERE Id = $id
            AND CharacterId = $character
            """;

        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$content", content);
        cmd.Parameters.AddWithValue("$character", characterId);

        cmd.ExecuteNonQuery();
    }

    public void Delete(string characterId, string id)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();

        cmd.CommandText = """
            DELETE FROM CharacterMemories
            WHERE Id = $id
            AND CharacterId = $character
            """;

        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$character", characterId);

        cmd.ExecuteNonQuery();
    }

    public void Clear(string characterId)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();

        cmd.CommandText = """
            DELETE FROM CharacterMemories
            WHERE CharacterId = $character
            """;

        cmd.Parameters.AddWithValue(
            "$character", characterId);

        cmd.ExecuteNonQuery();
    }
}