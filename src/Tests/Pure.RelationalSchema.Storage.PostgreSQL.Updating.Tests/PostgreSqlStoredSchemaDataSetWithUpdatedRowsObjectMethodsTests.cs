using System.Diagnostics;
using System.Reflection;
using System.Text;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Updating.Tests.Fakes;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Updating.Tests;

public sealed record PostgreSqlStoredSchemaDataSetWithUpdatedRowsObjectMethodsTests
    : IAsyncLifetime,
        IDisposable
{
    private DatabaseFixture? _fixture;

    [Fact]
    public void ThrowsOnToStringWithoutUpdatingRows()
    {
        _ = Assert.Throws<NotSupportedException>(() => RenamingEveryUser().ToString());
        AssertNotUpdated();
    }

    [Fact]
    public void ThrowsOnGetHashCodeWithoutUpdatingRows()
    {
        _ = Assert.Throws<NotSupportedException>(() => RenamingEveryUser().GetHashCode());
        AssertNotUpdated();
    }

    [Fact]
    public void ThrowsOnEqualsWithoutUpdatingRows()
    {
        _ = Assert.Throws<NotSupportedException>(() =>
            RenamingEveryUser().Equals(RenamingEveryUser())
        );
        AssertNotUpdated();
    }

    [Fact]
    public void ThrowsOnEqualsWithItself()
    {
        PostgreSqlStoredSchemaDataSetWithUpdatedRows dataSet = RenamingEveryUser();

        _ = Assert.Throws<NotSupportedException>(() => dataSet.Equals(dataSet));
    }

    [Fact]
    public void ThrowsOnEqualsWithNull()
    {
        _ = Assert.Throws<NotSupportedException>(() => RenamingEveryUser().Equals(null));
    }

    [Fact]
    public void ThrowsOnEqualsWithAnotherType()
    {
        _ = Assert.Throws<NotSupportedException>(() =>
            RenamingEveryUser().Equals(new object())
        );
    }

    [Fact]
    public void ThrowsOnPrintMembersWithoutUpdatingRows()
    {
        AssertPrintMembersThrows(RenamingEveryUser());
        AssertNotUpdated();
    }

    [Fact]
    public void TableDataSetThrowsOnToStringWithoutUpdatingRows()
    {
        _ = Assert.Throws<NotSupportedException>(() => RenamedUsers().ToString());
        AssertNotUpdated();
    }

    [Fact]
    public void TableDataSetThrowsOnGetHashCodeWithoutUpdatingRows()
    {
        _ = Assert.Throws<NotSupportedException>(() => RenamedUsers().GetHashCode());
        AssertNotUpdated();
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithoutUpdatingRows()
    {
        _ = Assert.Throws<NotSupportedException>(() =>
            RenamedUsers().Equals(RenamedUsers())
        );
        AssertNotUpdated();
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithItself()
    {
        IStoredTableDataSet tableDataSet = RenamedUsers();

        _ = Assert.Throws<NotSupportedException>(() => tableDataSet.Equals(tableDataSet));
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithNull()
    {
        _ = Assert.Throws<NotSupportedException>(() => RenamedUsers().Equals(null));
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithAnotherType()
    {
        _ = Assert.Throws<NotSupportedException>(() =>
            RenamedUsers().Equals(new object())
        );
    }

    [Fact]
    public void TableDataSetThrowsOnPrintMembersWithoutUpdatingRows()
    {
        AssertPrintMembersThrows(RenamedUsers());
        AssertNotUpdated();
    }

    [Fact]
    public void TableDataSetIsTheTypeWithThrowingObjectMethods()
    {
        _ = Assert.IsType<PostgreSqlStoredTableDataSetWithUpdatedRows>(RenamedUsers());
    }

    [Theory]
    [InlineData(nameof(PostgreSqlStoredTableDataSetWithUpdatedRows.TableSchema))]
    [InlineData(nameof(PostgreSqlStoredTableDataSetWithUpdatedRows.ElementType))]
    [InlineData(nameof(PostgreSqlStoredTableDataSetWithUpdatedRows.Expression))]
    [InlineData(nameof(PostgreSqlStoredTableDataSetWithUpdatedRows.Provider))]
    public void TableDataSetHidesPropertyFromDebugger(string property)
    {
        Assert.Equal(
            DebuggerBrowsableState.Never,
            typeof(PostgreSqlStoredTableDataSetWithUpdatedRows)
                .GetProperty(property)!
                .GetCustomAttribute<DebuggerBrowsableAttribute>()!
                .State
        );
    }

    public void Dispose()
    {
        _fixture?.Dispose();
    }

    public Task DisposeAsync()
    {
        Dispose();
        return Task.CompletedTask;
    }

    public Task InitializeAsync()
    {
        _fixture = new DatabaseFixture();
        _fixture.Seed(_fixture.Users, ["1", "Alice", "30", "true"]);
        return Task.CompletedTask;
    }

    private static void AssertPrintMembersThrows(object instance)
    {
        MethodInfo printMembers = instance
            .GetType()
            .GetMethod("PrintMembers", BindingFlags.Instance | BindingFlags.NonPublic)!;

        TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
            () => printMembers.Invoke(instance, [new StringBuilder()])
        );
        _ = Assert.IsType<NotSupportedException>(exception.InnerException);
    }

    private void AssertNotUpdated()
    {
        Assert.Equal(["1|Alice|30|true"], _fixture!.Stored(_fixture.Users));
    }

    private IStoredTableDataSet RenamedUsers()
    {
        return RenamingEveryUser()[_fixture!.Users];
    }

    private PostgreSqlStoredSchemaDataSetWithUpdatedRows RenamingEveryUser()
    {
        return new PostgreSqlStoredSchemaDataSetWithUpdatedRows(
            new FakeStoredSchemaDataSet(_fixture!.Schema, _fixture.Connection, _ => []),
            [
                new TableUpdates(
                    _fixture.Users,
                    new Update(
                        [],
                        [
                            new KeyValuePair<IColumn, ICell>(
                                _fixture.Name,
                                new Cell(new String("Renamed"))
                            ),
                        ]
                    )
                ),
            ]
        );
    }
}
