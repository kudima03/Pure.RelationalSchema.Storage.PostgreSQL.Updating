using System.Data;
using Npgsql;
using Pure.Collections.Generic;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Updating.Tests.Fakes;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Updating.Tests;

/// <summary>
/// The update of <see cref="ShiftingName"/> moves the name A to B when it runs once
/// and on to C when it runs twice, so the stored name tells how often it ran.
/// </summary>
public sealed record PostgreSqlStoredSchemaDataSetWithUpdatedRowsAsyncTests
    : IAsyncLifetime,
        IDisposable
{
    private const string UpdatedOnce = "1|B|30|true";

    private DatabaseFixture? _fixture;

    [Fact]
    public async Task AsynchronousEnumerationUpdatesRowsOnce()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);

        _ = await users.ToArrayAsync();
        _ = await users.ToArrayAsync();

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task ConcurrentAsynchronousEnumerationsUpdateRowsOnce()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);

        _ = await Task.WhenAll(
            users.ToArrayAsync().AsTask(),
            users.ToArrayAsync().AsTask()
        );

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task SynchronousAccessAfterAsynchronousEnumerationDoesNotUpdateAgain()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);

        _ = await users.ToArrayAsync();
        _ = users.Expression;
        _ = users.Provider;
        _ = users.TableSchema;
        _ = users.ElementType;
        _ = users.AsEnumerable().Count();

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationAfterExpressionDoesNotUpdateAgain()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);

        _ = users.Expression;
        _ = await users.ToArrayAsync();

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationAfterProviderDoesNotUpdateAgain()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);

        _ = users.Provider;
        _ = await users.ToArrayAsync();

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationAfterEnumerationDoesNotUpdateAgain()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);

        _ = users.AsEnumerable().Count();
        _ = await users.ToArrayAsync();

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task CancellationReachesCommand()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);
        using IDbConnection locking = _fixture.Locking(_fixture.Users);
        using CancellationTokenSource cancellation = new(TimeSpan.FromMilliseconds(500));

        OperationCanceledException exception =
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
                await users.ToArrayAsync(cancellation.Token)
            );

        Assert.Equal(
            PostgresErrorCodes.QueryCanceled,
            Assert.IsType<PostgresException>(exception.InnerException).SqlState
        );
    }

    [Fact]
    public async Task CancelledUpdateIsNotApplied()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);
        using (IDbConnection locking = _fixture.Locking(_fixture.Users))
        {
            using CancellationTokenSource cancellation = new(
                TimeSpan.FromMilliseconds(500)
            );
            _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
                await users.ToArrayAsync(cancellation.Token)
            );
        }

        Assert.Equal(["1|A|30|true"], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task CancelledUpdateRunsOnNextEnumeration()
    {
        IStoredTableDataSet users = ShiftingName(_fixture!.Connection);
        using (IDbConnection locking = _fixture.Locking(_fixture.Users))
        {
            using CancellationTokenSource cancellation = new(
                TimeSpan.FromMilliseconds(500)
            );
            _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
                await users.ToArrayAsync(cancellation.Token)
            );
        }

        _ = await users.ToArrayAsync();

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationOverNonDbConnectionUpdatesRowsOnce()
    {
        IStoredTableDataSet users = ShiftingName(
            new NonDbConnection(_fixture!.Connection)
        );

        _ = await users.ToArrayAsync();
        _ = await users.ToArrayAsync();

        Assert.Equal([UpdatedOnce], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationWithoutStatementsYieldsWrappedRows()
    {
        _fixture!.Seed(_fixture.Users, ["1", "A", "30", "true"]);
        IPostgreSqlStoredSchemaDataSet dataSet =
            new PostgreSqlStoredSchemaDataSetWithUpdatedRows(
                Stored(_fixture.Connection, 2),
                [new TableUpdates(_fixture.Users, new Update([], []))]
            );

        IRow[] rows = await dataSet[_fixture.Users].ToArrayAsync();

        Assert.Equal(2, rows.Length);
        Assert.Equal(["1|A|30|true"], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationOverNonDbConnectionYieldsWrappedRows()
    {
        IStoredTableDataSet users = ShiftingName(
            new NonDbConnection(_fixture!.Connection),
            2
        );

        IRow[] rows = await users.ToArrayAsync();

        Assert.Equal(2, rows.Length);
    }

    [Fact]
    public async Task AsynchronousEnumerationRunsNonAdjacentGroupingsOfTable()
    {
        IStoredTableDataSet users = ShiftingNameAndAgeBetweenOrders(
            _fixture!.Connection
        );

        _ = await users.ToArrayAsync();
        _ = await users.ToArrayAsync();

        Assert.Equal(["1|B|31|true"], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationOverNonDbConnectionRunsNonAdjacentGroupings()
    {
        IStoredTableDataSet users = ShiftingNameAndAgeBetweenOrders(
            new NonDbConnection(_fixture!.Connection)
        );

        _ = await users.ToArrayAsync();
        _ = await users.ToArrayAsync();

        Assert.Equal(["1|B|31|true"], _fixture.Stored(_fixture.Users));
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
        return Task.CompletedTask;
    }

    private static KeyValuePair<IColumn, ICell> Cell(IColumn column, string value)
    {
        return new KeyValuePair<IColumn, ICell>(column, new Cell(new String(value)));
    }

    private IStoredTableDataSet ShiftingName(IDbConnection connection, int rowsCount = 0)
    {
        _fixture!.Seed(_fixture.Users, ["1", "A", "30", "true"]);
        return new PostgreSqlStoredSchemaDataSetWithUpdatedRows(
            Stored(connection, rowsCount),
            [
                new TableUpdates(
                    _fixture.Users,
                    new Update([Cell(_fixture.Name, "B")], [Cell(_fixture.Name, "C")]),
                    new Update([Cell(_fixture.Name, "A")], [Cell(_fixture.Name, "B")])
                ),
            ]
        )[_fixture.Users];
    }

    private IStoredTableDataSet ShiftingNameAndAgeBetweenOrders(IDbConnection connection)
    {
        _fixture!.Seed(_fixture.Users, ["1", "A", "30", "true"]);
        return new PostgreSqlStoredSchemaDataSetWithUpdatedRows(
            Stored(connection, 0),
            [
                new TableUpdates(
                    _fixture.Users,
                    new Update([Cell(_fixture.Name, "B")], [Cell(_fixture.Name, "C")]),
                    new Update([Cell(_fixture.Name, "A")], [Cell(_fixture.Name, "B")])
                ),
                new TableUpdates(
                    _fixture.Orders,
                    new Update([], [Cell(_fixture.Note, "Between")])
                ),
                new TableUpdates(
                    _fixture.Users,
                    new Update([Cell(_fixture.Age, "30")], [Cell(_fixture.Age, "31")])
                ),
            ]
        )[_fixture.Users];
    }

    private FakeStoredSchemaDataSet Stored(IDbConnection connection, int rowsCount)
    {
        return new FakeStoredSchemaDataSet(
            _fixture!.Schema,
            connection,
            table =>
                Enumerable
                    .Range(0, rowsCount)
                    .Select(_ => new Row(
                        new Dictionary<IColumn, IColumn, ICell>(
                            table.Columns,
                            column => column,
                            column => new Cell(new String("1")),
                            column => new ColumnHash(column)
                        )
                    ))
        );
    }
}
