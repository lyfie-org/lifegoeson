using Iamalive.Data;
using Iamalive.Data.Migrations;
using Iamalive.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Iamalive.Tests;

public sealed class MigratorTests : IDisposable
{
    private static readonly Migration CreateNotes = new(1, "notes", "create table note (id integer primary key, body text not null) strict;");
    private static readonly Migration AddTitle = new(2, "title", "alter table note add column title text;");
    private static readonly Migration Broken = new(3, "broken", "alter table note add column color text; alter table missing add column x text;");

    private static readonly Migration Owners = new(
        1,
        "owners",
        """
        create table owner (id integer primary key) strict;
        create table pet (id integer primary key, owner_id integer not null references owner (id)) strict;
        insert into owner (id) values (1);
        insert into pet (id, owner_id) values (1, 1);
        """);

    private static readonly Migration RebuildOwners = new(
        2,
        "rebuild owners",
        """
        create table owner_rebuilt (id integer primary key, name text) strict;
        insert into owner_rebuilt (id) select id from owner;
        drop table owner;
        alter table owner_rebuilt rename to owner;
        """);

    private static readonly Migration OrphanPets = new(2, "orphans", "delete from owner;");

    private readonly DataDirectory directory = new(ScratchFolder.Create());
    private readonly Migrator migrator;
    private readonly SqliteDatabase database;

    public MigratorTests()
    {
        database = new SqliteDatabase(directory);
        migrator = new Migrator(database, directory, TimeProvider.System, NullLogger<Migrator>.Instance);
    }

    [Fact]
    public void AFreshDatabaseIsMigratedWithoutASnapshot()
    {
        migrator.Apply([CreateNotes]);

        Assert.Equal(["note", "schema_migration"], Tables());
        Assert.False(Directory.Exists(directory.SnapshotFolder));
    }

    [Fact]
    public void UpgradingAnExistingDatabaseTakesASnapshotFirst()
    {
        migrator.Apply([CreateNotes]);

        migrator.Apply([CreateNotes, AddTitle]);

        var snapshot = Assert.Single(Directory.GetFiles(directory.SnapshotFolder));
        Assert.Contains("before-v2", snapshot);
        Assert.Equal(["note", "schema_migration"], Tables(snapshot));
    }

    [Fact]
    public void AFailedMigrationChangesNothingAndNamesTheSnapshot()
    {
        migrator.Apply([CreateNotes]);

        var failure = Assert.Throws<MigrationFailedException>(() => migrator.Apply([CreateNotes, AddTitle, Broken]));

        Assert.NotNull(failure.Snapshot);
        Assert.True(File.Exists(failure.Snapshot));
        Assert.Equal(["body", "id"], Columns("note"));
    }

    [Fact]
    public void AnUpgradeThatKeepsFailingLeavesOneSnapshot()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero));
        var restarting = new Migrator(database, directory, clock, NullLogger<Migrator>.Instance);
        restarting.Apply([CreateNotes]);

        for (var restart = 0; restart < 3; restart++)
        {
            Assert.Throws<MigrationFailedException>(() => restarting.Apply([CreateNotes, AddTitle, Broken]));
            clock.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.EndsWith("20261218090200.db", Assert.Single(Directory.GetFiles(directory.SnapshotFolder)), StringComparison.Ordinal);
    }

    [Fact]
    public void AMigrationCanRebuildATableThatOtherRowsPointAt()
    {
        migrator.Apply([Owners]);

        migrator.Apply([Owners, RebuildOwners]);

        Assert.Equal(["id", "name"], Columns("owner"));
        Assert.Equal(1L, Scalar("select count(*) from pet join owner on owner.id = pet.owner_id"));
    }

    [Fact]
    public void AMigrationThatLeavesRowsPointingAtNothingChangesNothing()
    {
        migrator.Apply([Owners]);

        var failure = Assert.Throws<MigrationFailedException>(() => migrator.Apply([Owners, OrphanPets]));

        Assert.Contains("point at rows that no longer exist", failure.Message, StringComparison.Ordinal);
        Assert.Equal(1L, Scalar("select count(*) from pet"));
    }

    [Fact]
    public void ApplyingTheSameMigrationsTwiceDoesNothing()
    {
        migrator.Apply([CreateNotes, AddTitle]);

        migrator.Apply([CreateNotes, AddTitle]);

        Assert.False(Directory.Exists(directory.SnapshotFolder));
    }

    [Fact]
    public void AnOlderVersionRefusesADatabaseANewerVersionUpgraded()
    {
        migrator.Apply([CreateNotes, AddTitle]);

        var refusal = Assert.Throws<DatabaseTooNewException>(() => migrator.Apply([CreateNotes]));

        Assert.Contains("schema 2", refusal.Message);
        Assert.Contains("only knows schema 1", refusal.Message);
        Assert.Equal(["body", "id", "title"], Columns("note"));
    }

    [Fact]
    public void TheShippedMigrationsApplyCleanly()
    {
        migrator.Apply(Migrator.Embedded);

        Assert.Equal(["data_protection_key", "schema_migration"], Tables());
    }

    private List<string> Tables(string? file = null)
    {
        using var connection = new SqliteConnection($"Data Source={file ?? directory.DatabaseFile}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "select name from sqlite_schema where type = 'table' order by name";
        return Read(command);
    }

    private List<string> Columns(string table)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"select name from pragma_table_info('{table}') order by name";
        return Read(command);
    }

    private long Scalar(string sql)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)command.ExecuteScalar()!;
    }

    private static List<string> Read(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory.Root, recursive: true);
    }
}
