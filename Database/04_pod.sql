USE HaulSyncDb;
GO
IF COL_LENGTH('dbo.Agreements', 'PodPhoto') IS NULL
    ALTER TABLE dbo.Agreements ADD PodPhoto NVARCHAR(260) NULL;
IF COL_LENGTH('dbo.Agreements', 'PodSignedBy') IS NULL
    ALTER TABLE dbo.Agreements ADD PodSignedBy NVARCHAR(120) NULL;
GO
