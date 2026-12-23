BEGIN TRANSACTION;
GO

IF NOT EXISTS(SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223110901_IndiciPrestazioni')
BEGIN
    CREATE INDEX [IX_Quotations_Status] ON [Docs].[Quotations] ([Status]) INCLUDE ([JobId], [ExpirationDate], [IsDeleted]);
END;
GO

IF NOT EXISTS(SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223110901_IndiciPrestazioni')
BEGIN
    CREATE INDEX [IX_Orders_Status] ON [Docs].[Orders] ([Status]) INCLUDE ([JobId], [ExpirationDate], [IsDeleted]);
END;
GO

IF NOT EXISTS(SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223110901_IndiciPrestazioni')
BEGIN
    CREATE INDEX [IX_Jobs_Status] ON [Docs].[Jobs] ([Status]) INCLUDE ([Number], [ExpirationDate], [IsDeleted]);
END;
GO

IF NOT EXISTS(SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223110901_IndiciPrestazioni')
BEGIN
    CREATE INDEX [IX_Activities_End_Start] ON [Docs].[Activities] ([End], [Start]) INCLUDE ([OperatorId], [IsDeleted]);
END;
GO

IF NOT EXISTS(SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223110901_IndiciPrestazioni')
BEGIN
    CREATE INDEX [IX_Activities_Status] ON [Docs].[Activities] ([Status]) INCLUDE ([JobId], [End], [IsDeleted]);
END;
GO

IF NOT EXISTS(SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223110901_IndiciPrestazioni')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223110901_IndiciPrestazioni', N'7.0.5');
END;
GO

COMMIT;
GO

