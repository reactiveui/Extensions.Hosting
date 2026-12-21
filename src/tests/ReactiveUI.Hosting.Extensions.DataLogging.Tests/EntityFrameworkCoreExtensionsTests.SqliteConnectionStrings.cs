// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias Sqlite;

using CsCheck;
using Microsoft.Data.Sqlite;
using SqliteExtensions = Sqlite::ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.HostBuilderEntityFrameworkCoreExtensions;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for the SQLite connection string factories.</summary>
public partial class EntityFrameworkCoreExtensionsTests
{
    /// <summary>The characters that need quoting in a connection string, mixed with plain ones.</summary>
    private const string AwkwardCharacters = " ;=\"'a.";

    /// <summary>Generates database names and paths from plain text, text with quoting characters, and text with surrounding spaces.</summary>
    private static readonly Gen<string> _databaseNames = Gen.OneOf(
        Gen.String[Gen.Char.AlphaNumeric, 1, 6],
        Gen.String[Gen.Char[AwkwardCharacters], 1, 6],
        Gen.String[1, 8]).Where(static name => !string.IsNullOrWhiteSpace(name));

    /// <summary>Generates database names including missing and blank ones.</summary>
    private static readonly Gen<string?> _optionalDatabaseNames = Gen.OneOf(
        _databaseNames.Select(static name => (string?)name),
        Gen.String[Gen.Char[" \t"], 0, 3].Select(static name => (string?)name),
        Gen.Bool.Select(static ignored => (string?)null));

    /// <summary>Verifies a file path survives the connection string, whatever characters it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateFileConnectionString_AnyPath_RoundTripsThroughTheConnectionStringBuilder() =>
        await Assert.That(static () => _databaseNames.Sample(FilePathRoundTrips)).ThrowsNothing();

    /// <summary>Verifies paths made of connection string syntax stay one data source value.</summary>
    /// <param name="path">A path that is connection string syntax or has surrounding spaces.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("=")]
    [Arguments(";")]
    [Arguments("\"")]
    [Arguments(" a ")]
    public async Task CreateFileConnectionString_ConnectionStringSyntaxInPath_StaysOneValue(string path) =>
        await Assert.That(FilePathRoundTrips(path)).IsTrue();

    /// <summary>Verifies a blank or missing file path is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateFileConnectionString_BlankPath_IsRejected() =>
        await Assert.That(static () => Gen.String[Gen.Char[" \t"], 0, 3].Sample(BlankPathIsRejected)).ThrowsNothing();

    /// <summary>Verifies an in-memory name survives the connection string and selects a shared in-memory database, and a missing name selects the private one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateInMemoryConnectionString_AnyName_SelectsTheNamedSharedMemoryDatabase() =>
        await Assert.That(static () => _optionalDatabaseNames.Sample(MemoryNameRoundTrips)).ThrowsNothing();

    /// <summary>Verifies the parameterless factory equals the factory given a missing name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateInMemoryConnectionString_NoName_EqualsMissingName() =>
        await Assert.That(SqliteExtensions.CreateInMemoryConnectionString()).IsEqualTo(SqliteExtensions.CreateInMemoryConnectionString(null));

    /// <summary>Checks one file path.</summary>
    /// <param name="path">The path.</param>
    /// <returns>true when the builder reads the same path back.</returns>
    private static bool FilePathRoundTrips(string path) =>
        new SqliteConnectionStringBuilder(SqliteExtensions.CreateFileConnectionString(path)).DataSource == path;

    /// <summary>Checks one blank path.</summary>
    /// <param name="path">The blank path.</param>
    /// <returns>true when the factory rejects it with an argument exception.</returns>
    private static bool BlankPathIsRejected(string path) =>
        Record(() => SqliteExtensions.CreateFileConnectionString(path)) is ArgumentException;

    /// <summary>Checks one in-memory name.</summary>
    /// <param name="name">The name, or null.</param>
    /// <returns>true when the builder reads the expected database back.</returns>
    private static bool MemoryNameRoundTrips(string? name)
    {
        var builder = new SqliteConnectionStringBuilder(SqliteExtensions.CreateInMemoryConnectionString(name));
        return string.IsNullOrWhiteSpace(name)
            ? builder.DataSource == ":memory:" && builder.Mode == SqliteOpenMode.ReadWriteCreate
            : builder.DataSource == name && builder.Mode == SqliteOpenMode.Memory && builder.Cache == SqliteCacheMode.Shared;
    }

    /// <summary>Runs an action and returns what it threw.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The exception thrown, or null.</returns>
    private static Exception? Record(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
