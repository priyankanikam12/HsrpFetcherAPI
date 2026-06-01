-- ============================================================
-- HSRP Fetcher - Database Setup Script
-- Run this on: IOT_DATA database
-- Server: epc-db.ccbwwugws73u.us-east-1.rds.amazonaws.com
-- ============================================================

USE [IOT_DATA];
GO

-- ─── Table: HsrpOrders ────────────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='HsrpOrders' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[HsrpOrders] (
        [Id]                INT             IDENTITY(1,1)   NOT NULL,
        [DealerName]        NVARCHAR(200)   NOT NULL        DEFAULT '',
        [DealerCode]        NVARCHAR(50)    NOT NULL        DEFAULT '',
        [ChassisNo]         NVARCHAR(100)   NOT NULL        DEFAULT '',
        [VehicleRegNo]      NVARCHAR(50)    NOT NULL        DEFAULT '',
        [OrderCreationDate] DATE            NOT NULL,
        [FetchedAt]         DATETIME2       NOT NULL        DEFAULT GETUTCDATE(),

        CONSTRAINT [PK_HsrpOrders] PRIMARY KEY CLUSTERED ([Id] ASC)
    );

    PRINT 'Table HsrpOrders created.';
END
ELSE
    PRINT 'Table HsrpOrders already exists.';
GO

-- ─── Unique Index: prevent duplicates ─────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_HsrpOrders_Unique')
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_HsrpOrders_Unique]
    ON [dbo].[HsrpOrders] ([ChassisNo], [VehicleRegNo], [OrderCreationDate]);

    PRINT 'Unique index IX_HsrpOrders_Unique created.';
END
GO

-- ─── Index: Date lookup ───────────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_HsrpOrders_OrderCreationDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_HsrpOrders_OrderCreationDate]
    ON [dbo].[HsrpOrders] ([OrderCreationDate]);
END
GO

-- ─── Index: Dealer code lookup ────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_HsrpOrders_DealerCode')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_HsrpOrders_DealerCode]
    ON [dbo].[HsrpOrders] ([DealerCode]);
END
GO

-- ─── Table: HsrpFetchLogs ─────────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='HsrpFetchLogs' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[HsrpFetchLogs] (
        [Id]              INT           IDENTITY(1,1) NOT NULL,
        [FetchedAt]       DATETIME2     NOT NULL      DEFAULT GETUTCDATE(),
        [Success]         BIT           NOT NULL      DEFAULT 0,
        [RecordsFetched]  INT           NOT NULL      DEFAULT 0,
        [RecordsInserted] INT           NOT NULL      DEFAULT 0,
        [RecordsSkipped]  INT           NOT NULL      DEFAULT 0,
        [ErrorMessage]    NVARCHAR(2000) NULL,
        [DurationMs]      BIGINT        NOT NULL      DEFAULT 0,

        CONSTRAINT [PK_HsrpFetchLogs] PRIMARY KEY CLUSTERED ([Id] ASC)
    );

    PRINT 'Table HsrpFetchLogs created.';
END
ELSE
    PRINT 'Table HsrpFetchLogs already exists.';
GO

-- Index on FetchedAt
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_HsrpFetchLogs_FetchedAt')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_HsrpFetchLogs_FetchedAt]
    ON [dbo].[HsrpFetchLogs] ([FetchedAt] DESC);
END
GO

-- ─── EF Migrations History table (required if using EF Migrate) ───────────────
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='__EFMigrationsHistory' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId]    NVARCHAR(150) NOT NULL,
        [ProductVersion] NVARCHAR(32)  NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

PRINT '=== HSRP Database setup complete ===';
GO
