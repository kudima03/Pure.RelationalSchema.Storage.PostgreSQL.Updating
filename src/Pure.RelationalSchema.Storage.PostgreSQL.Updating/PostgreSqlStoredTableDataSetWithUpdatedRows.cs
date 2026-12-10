using System.Collections;
using System.Data;
using System.Linq.Expressions;
using Pure.Primitives.Abstractions.String;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Updating;

internal sealed record PostgreSqlStoredTableDataSetWithUpdatedRows : IStoredTableDataSet
{
    private readonly IStoredTableDataSet _dataSet;

    private readonly OnceExecutedStatements _rowsUpdated;

    public PostgreSqlStoredTableDataSetWithUpdatedRows(
        IStoredTableDataSet dataSet,
        IDbConnection connection,
        IString schemaName,
        IEnumerable<
            IGrouping<
                IEnumerable<KeyValuePair<IColumn, ICell>>,
                KeyValuePair<IColumn, ICell>
            >
        > updates
    )
    {
        _dataSet = dataSet;
        _rowsUpdated = new OnceExecutedStatements(
            connection,
            updates
                .Where(update => update.Any())
                .Select(update => new UpdateStatement(
                    dataSet.TableSchema,
                    schemaName,
                    update
                ))
        );
    }

    public ITable TableSchema =>
        _rowsUpdated.Executed().BoolValue
            ? _dataSet.TableSchema
            : throw new ArgumentException("Value was not updated.");

    public Type ElementType =>
        _rowsUpdated.Executed().BoolValue
            ? _dataSet.ElementType
            : throw new ArgumentException("Value was not updated.");

    public Expression Expression =>
        _rowsUpdated.Executed().BoolValue
            ? _dataSet.Expression
            : throw new ArgumentException("Value was not updated.");

    public IQueryProvider Provider =>
        _rowsUpdated.Executed().BoolValue
            ? _dataSet.Provider
            : throw new ArgumentException("Value was not updated.");

    public IEnumerator<IRow> GetEnumerator()
    {
        return _rowsUpdated.Executed().BoolValue
            ? _dataSet.GetEnumerator()
            : throw new ArgumentException("Value was not updated.");
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public async IAsyncEnumerator<IRow> GetAsyncEnumerator(
        CancellationToken cancellationToken = default
    )
    {
        IAsyncEnumerable<IRow> rows = (
            await _rowsUpdated.ExecutedAsync(cancellationToken)
        ).BoolValue
            ? _dataSet
            : throw new ArgumentException("Value was not updated.");
        await foreach (IRow row in rows.WithCancellation(cancellationToken))
        {
            yield return row;
        }
    }
}
