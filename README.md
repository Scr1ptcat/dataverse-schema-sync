# Dataverse.SchemaSync

A minimal, idempotent CLI to **plan** and **apply** schema from SQL Server or PostgreSQL into **Microsoft Dataverse**.
It can also submit **bulk-delete** jobs and **publish** customizations.

## Features
- Provider switch: `SqlServer` or `Postgres` per environment
- Plan/Apply split with clear console plan output
- Idempotent creates (entities/attributes); safe to re-run
- Correct type mapping (bit→Boolean, nvarchar MAX→Memo, uuid→UniqueIdentifier, etc.)
- Safety rails for bulk delete (`--yes` required)

## Quickstart

1. Install .NET 8 SDK.
2. Fill in `appsettings.json` with your connection strings and environment keys.
3. Restore & build:
   ```bash
   dotnet restore
   dotnet build -c Release
   ```
4. Plan against SQL Server:
   ```bash
   dotnet run -- plan --env TIGER
   ```
5. Apply:
   ```bash
   dotnet run -- apply --env TIGER
   ```
6. Plan against Postgres:
   ```bash
   dotnet run -- plan --env PGDEV
   ```
7. Apply:
   ```bash
   dotnet run -- apply --env PGDEV
   ```

### Bulk delete (danger)
```bash
dotnet run -- delete --env TIGER eam_aamscomputer eam_belmanagecomputer --yes
```

### Publish customizations
```bash
dotnet run -- publish --env TIGER
```

## Notes
- `Provider` must be `SqlServer` or `Postgres`.
- For SQL Server, `max_length` from `sys.columns` is bytes (NVARCHAR uses 2 bytes/char). The mapper accounts for this.
- For Postgres, `character_maximum_length` is already characters; `text` is treated as unlimited (→ Dataverse Memo).
- `timestamp with time zone` and `timestamp without time zone` are both mapped to Dataverse Date+Time. If your SDK supports `DateTimeBehavior`, you can set `UserLocal` or `TimeZoneIndependent` as desired.
- Arrays (`_udt`) are skipped in the Postgres reader by default.
- This tool **creates** entities/attributes; it does not yet update attribute types. Changing a type in Dataverse is a bigger migration and intentionally out of scope.

## Packaging
You can install as a dotnet tool or containerize with a simple multi-stage `Dockerfile`. (Left out for brevity—you can add if you like.)

## Troubleshooting
- Make sure your application registration has Dataverse `user_impersonation` and metadata privileges.
- If entity/attribute creation succeeds but you don't see it, run `publish` or wait for background publish.
