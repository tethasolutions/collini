BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230080301_CambioPasswordObbligatorio'
)
BEGIN
    ALTER TABLE [Security].[Users] ADD [FailedLoginCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230080301_CambioPasswordObbligatorio'
)
BEGIN
    ALTER TABLE [Security].[Users] ADD [LockedUntil] datetimeoffset(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230080301_CambioPasswordObbligatorio'
)
BEGIN
    ALTER TABLE [Security].[Users] ADD [MustChangePassword] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230080301_CambioPasswordObbligatorio'
)
BEGIN
    EXEC(N'UPDATE [Security].[Users] SET [FailedLoginCount] = 0, [LockedUntil] = NULL, [MustChangePassword] = CAST(0 AS bit)
    WHERE [Id] = CAST(1 AS bigint);
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230080301_CambioPasswordObbligatorio'
)
BEGIN
    EXEC(N'UPDATE [Security].[Users] SET [MustChangePassword] = 1, [LastActivityAt] = NULL')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230080301_CambioPasswordObbligatorio'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230080301_CambioPasswordObbligatorio', N'10.0.16');
END;

COMMIT;
GO

