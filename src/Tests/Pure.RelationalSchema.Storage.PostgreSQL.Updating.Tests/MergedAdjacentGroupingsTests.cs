using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.ColumnType;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Updating.Tests.Fakes;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Updating.Tests;

using Column = Column.Column;
using Table = Table.Table;

public sealed record MergedAdjacentGroupingsTests
{
    private static readonly IColumn Id = new Column(new String("Id"), new IntColumnType());

    private static readonly ITable Users = new Table(new String("Users"), [Id], []);

    private static readonly ITable Orders = new Table(new String("Orders"), [Id], []);

    [Fact]
    public void YieldsNothingWithoutGroupings()
    {
        Assert.Empty(Merged());
    }

    [Fact]
    public void KeepsSingleGrouping()
    {
        Update update = Update("1");

        KeyValuePair<
            ITable,
            IEnumerable<
                IGrouping<
                    IEnumerable<KeyValuePair<IColumn, ICell>>,
                    KeyValuePair<IColumn, ICell>
                >
            >
        > entry = Assert.Single(Merged(new TableUpdates(Users, update)));

        Assert.Same(Users, entry.Key);
        Assert.Equal([update], entry.Value);
    }

    [Fact]
    public void MergesAdjacentGroupingsOfOneTableInOrder()
    {
        Update first = Update("1");
        Update second = Update("2");
        Update third = Update("3");

        KeyValuePair<
            ITable,
            IEnumerable<
                IGrouping<
                    IEnumerable<KeyValuePair<IColumn, ICell>>,
                    KeyValuePair<IColumn, ICell>
                >
            >
        > entry = Assert.Single(
            Merged(new TableUpdates(Users, first, second), new TableUpdates(Users, third))
        );

        Assert.Equal([first, second, third], entry.Value);
    }

    [Fact]
    public void MergesTablesEqualByHash()
    {
        ITable sameUsers = new Table(new String("Users"), [Id], []);

        KeyValuePair<
            ITable,
            IEnumerable<
                IGrouping<
                    IEnumerable<KeyValuePair<IColumn, ICell>>,
                    KeyValuePair<IColumn, ICell>
                >
            >
        > entry = Assert.Single(
            Merged(
                new TableUpdates(Users, Update("1")),
                new TableUpdates(sameUsers, Update("2"))
            )
        );

        Assert.Same(Users, entry.Key);
    }

    [Fact]
    public void KeepsGroupingsSeparatedByAnotherTableApart()
    {
        Update first = Update("1");
        Update between = Update("2");
        Update last = Update("3");

        IReadOnlyList<
            KeyValuePair<
                ITable,
                IEnumerable<
                    IGrouping<
                        IEnumerable<KeyValuePair<IColumn, ICell>>,
                        KeyValuePair<IColumn, ICell>
                    >
                >
            >
        > entries =
        [
            .. Merged(
                new TableUpdates(Users, first),
                new TableUpdates(Orders, between),
                new TableUpdates(Users, last)
            ),
        ];

        Assert.Equal([Users, Orders, Users], entries.Select(entry => entry.Key));
        Assert.Equal([first], entries[0].Value);
        Assert.Equal([between], entries[1].Value);
        Assert.Equal([last], entries[2].Value);
    }

    [Fact]
    public void NonGenericEnumerationYieldsEveryEntry()
    {
        Assert.Equal(
            2,
            new NonGenericItems(
                Merged(
                    new TableUpdates(Users, Update("1")),
                    new TableUpdates(Orders, Update("2"))
                )
            ).Count()
        );
    }

    private static MergedAdjacentGroupings<
        IGrouping<IEnumerable<KeyValuePair<IColumn, ICell>>, KeyValuePair<IColumn, ICell>>
    > Merged(params IEnumerable<TableUpdates> groupings)
    {
        return new MergedAdjacentGroupings<
            IGrouping<
                IEnumerable<KeyValuePair<IColumn, ICell>>,
                KeyValuePair<IColumn, ICell>
            >
        >(groupings);
    }

    private static Update Update(string id)
    {
        return new Update(
            [new KeyValuePair<IColumn, ICell>(Id, new Cell(new String(id)))],
            [new KeyValuePair<IColumn, ICell>(Id, new Cell(new String("0")))]
        );
    }
}
