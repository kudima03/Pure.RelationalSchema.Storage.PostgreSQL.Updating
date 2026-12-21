# Changelog

All notable changes to `Pure.RelationalSchema.Storage.PostgreSQL.Updating` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0-preview.1.0.0] - 2026-12-21

### Changed

- **Breaking:** updated Pure package dependencies: `Pure.Primitives` 4.1.0, `Pure.Primitives.Choices` 2.0.0, `Pure.Primitives.String.Operations` 2.0.0, `Pure.Linq.Conditions` 0.1.0-preview.1.0.0, `Pure.Collections.Generic` 0.1.0-preview.4.0.0, `Pure.RelationalSchema.HashCodes` 4.0.0, `Pure.RelationalSchema.Storage.Abstractions` 0.1.0-preview.4.3.0 and `Pure.RelationalSchema.Storage.PostgreSQL.Abstractions` 0.1.0-preview.0.2.1. `Pure.RelationalSchema.HashCodes` 4.0.0 computes different hashes, so the hash-based schema, table and column names change: tables created with the previous names are no longer found (persisted hashes must be recomputed and the objects renamed or recreated; see [Pure.RelationalSchema.Storage.PostgreSQL.Migration#31](https://github.com/kudima03/Pure.RelationalSchema.Storage.PostgreSQL.Migration/issues/31)). Looking up a table that is not among the supplied groupings throws `KeyNotFoundException` instead of `NotSupportedException`.
- **Breaking:** `PostgreSqlStoredSchemaDataSetWithUpdatedRows.Equals` now throws `NotSupportedException`, and so do `GetHashCode` and `ToString`, as in Pure.Primitives; the same holds for the table datasets returned by its indexer, `Values` and enumeration. Before, `Equals` returned `true` for the same instance and `false` for `null`, the table datasets compared their fields, `GetHashCode` threw only through a field, and `ToString` of a table dataset ran the table's `UPDATE`. This also affects `==` and `!=` between two different instances and APIs that call `Equals` internally, such as `List<T>.Contains`.

### Fixed

- A table supplied in more than one grouping no longer breaks the result (with `Pure.Collections.Generic` 0.1.0-preview.4.0.0 every member threw `ArgumentException` and no update ran). The groupings run in the order given. Adjacent groupings of one table are merged into one entry, and their updates run in order as one command. Groupings of one table that are separated by another table stay separate entries with separate commands. So touching the entries in order runs every update in the order given, also when an update relies on an earlier update of another table, such as a foreign key in `[Users, Orders, Users]`. The indexer returns a table dataset that runs all commands of its table in the order given. The later of two updates of the same row wins.
- Calling `ToString` on a table dataset of the result (`dataSet[table].ToString()`, also through string interpolation or logging), or inspecting one in the debugger, no longer runs the table's `UPDATE`.

## [0.1.0-preview.0.2.1] - 2026-12-10

### Changed

- Asynchronous enumeration of an updated table (`await foreach`, `ToArrayAsync`, ...) now runs the `UPDATE` asynchronously on the first `MoveNextAsync`, with `DbCommand.ExecuteNonQueryAsync` and the enumeration's `CancellationToken` when the connection is a `DbConnection` (as `NpgsqlConnection` is); other connections and every other member still run it synchronously.

### Fixed

- A table's command that fails or is cancelled is no longer remembered as failed: the next access runs it again instead of rethrowing the first exception. A command that succeeded still runs only once, whichever member of the table dataset reads it first.

## [0.1.0-preview.0.2.0] - 2026-11-11

### Added

- .NET 11 support: the library now also targets `net11.0`.

### Changed

- Updated Pure package dependencies to their .NET 11 releases.

## [0.1.0-preview.0.1.0] - 2026-11-05

### Added

- Row updating: `PostgreSqlStoredSchemaDataSetWithUpdatedRows` wraps an `IPostgreSqlStoredSchemaDataSet` and lazily applies updates grouped by table. Each update is a grouping whose key is the cells identifying the stored rows and whose elements are the cells to set; it becomes one `UPDATE … SET … WHERE …` statement (no `WHERE` for an empty key, so it updates every row), and a table's statements run in the supplied order as one command. Updates with nothing to set are skipped, and embedded single quotes in values are escaped.

[Unreleased]: https://github.com/kudima03/Pure.RelationalSchema.Storage.PostgreSQL.Updating/compare/0.1.0-preview.1.0.0...HEAD
[0.1.0-preview.1.0.0]: https://github.com/kudima03/Pure.RelationalSchema.Storage.PostgreSQL.Updating/compare/0.1.0-preview.0.2.1...0.1.0-preview.1.0.0
[0.1.0-preview.0.2.1]: https://github.com/kudima03/Pure.RelationalSchema.Storage.PostgreSQL.Updating/compare/0.1.0-preview.0.2.0...0.1.0-preview.0.2.1
[0.1.0-preview.0.2.0]: https://github.com/kudima03/Pure.RelationalSchema.Storage.PostgreSQL.Updating/compare/0.1.0-preview.0.1.0...0.1.0-preview.0.2.0
[0.1.0-preview.0.1.0]: https://github.com/kudima03/Pure.RelationalSchema.Storage.PostgreSQL.Updating/releases/tag/0.1.0-preview.0.1.0
