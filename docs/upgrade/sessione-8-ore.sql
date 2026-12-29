BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229212440_UltimaAttivitaUtente'
)
BEGIN
    ALTER TABLE [Security].[Users] ADD [LastActivityAt] datetimeoffset(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229212440_UltimaAttivitaUtente'
)
BEGIN
    EXEC(N'UPDATE [Security].[Users] SET [LastActivityAt] = NULL
    WHERE [Id] = CAST(1 AS bigint);
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229212440_UltimaAttivitaUtente'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229212440_UltimaAttivitaUtente', N'10.0.16');
END;

COMMIT;
GO

