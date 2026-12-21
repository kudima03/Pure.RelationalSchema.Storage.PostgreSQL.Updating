using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Text;
using Pure.Primitives.Abstractions.Bool;
using Pure.Primitives.Bool;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Updating;

internal sealed record PostgreSqlStoredTableDataSetWithUpdatedRows : IStoredTableDataSet
{
    private readonly IStoredTableDataSet _dataSet;

    private readonly IEnumerable<OnceExecutedStatements> _runs;

    public PostgreSqlStoredTableDataSetWithUpdatedRows(
        IStoredTableDataSet dataSet,
        IEnumerable<OnceExecutedStatements> runs
    )
    {
        _dataSet = dataSet;
        _runs = runs;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public ITable TableSchema =>
        Executed().BoolValue
            ? _dataSet.TableSchema
            : throw new ArgumentException("Value was not updated.");

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public Type ElementType =>
        Executed().BoolValue
            ? _dataSet.ElementType
            : throw new ArgumentException("Value was not updated.");

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public Expression Expression =>
        Executed().BoolValue
            ? _dataSet.Expression
            : throw new ArgumentException("Value was not updated.");

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public IQueryProvider Provider =>
        Executed().BoolValue
            ? _dataSet.Provider
            : throw new ArgumentException("Value was not updated.");

    public IEnumerator<IRow> GetEnumerator()
    {
        return Executed().BoolValue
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
        IAsyncEnumerable<IRow> rows = (await ExecutedAsync(cancellationToken)).BoolValue
            ? _dataSet
            : throw new ArgumentException("Value was not updated.");
        await foreach (IRow row in rows.WithCancellation(cancellationToken))
        {
            yield return row;
        }
    }

    private IBool Executed()
    {
        foreach (OnceExecutedStatements run in _runs)
        {
            _ = run.Executed();
        }

        return new True();
    }

    private async Task<IBool> ExecutedAsync(CancellationToken cancellationToken)
    {
        foreach (OnceExecutedStatements run in _runs)
        {
            _ = await run.ExecutedAsync(cancellationToken);
        }

        return new True();
    }

    public bool Equals(PostgreSqlStoredTableDataSetWithUpdatedRows? other)
    {
        throw new NotSupportedException();
    }

    public override int GetHashCode()
    {
        throw new NotSupportedException();
    }

    public override string ToString()
    {
        throw new NotSupportedException();
    }

    [SuppressMessage(
        "CodeQuality",
        "IDE0051",
        Justification = "Replaces the generated PrintMembers, which reads the properties"
            + " and so would run the UPDATE."
    )]
    private bool PrintMembers(StringBuilder builder)
    {
        throw new NotSupportedException();
    }
}
