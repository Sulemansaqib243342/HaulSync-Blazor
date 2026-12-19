USE HaulSyncDb;
GO
IF OBJECT_ID(N'dbo.Bids', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bids (
        Id        UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Bids PRIMARY KEY,
        LoadId    NVARCHAR(12)     NOT NULL CONSTRAINT FK_Bids_Load REFERENCES dbo.Loads(Id),
        DriverId  UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Bids_Driver REFERENCES dbo.Users(Id),
        Amount    DECIMAL(10,2)    NOT NULL,
        Note      NVARCHAR(300)    NOT NULL DEFAULT N'',
        Status    NVARCHAR(12)     NOT NULL DEFAULT N'Pending', -- Pending | Accepted | Rejected
        Created   DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_Bids_Load ON dbo.Bids(LoadId, Created DESC);
END;
GO
