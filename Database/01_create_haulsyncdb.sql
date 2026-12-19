gjsf/* =====================================================================
  
   ===================================================================== */
IF DB_ID(N'HaulSyncDb') IS NULL CREATE DATABASE HaulSyncDb;
GO
USE HaulSyncDb;
GO

/* drop in child-to-parent order so the script can be re-run */
DROP TABLE IF EXISTS dbo.Mails, dbo.Reviews, dbo.Invoices, dbo.Notifications, dbo.Messages,
                     dbo.TrackEvents, dbo.Agreements, dbo.Docs, dbo.Loads, dbo.Vehicles, dbo.Users;
DROP SEQUENCE IF EXISTS dbo.LoadSeq, dbo.InvoiceSeq;
GO

CREATE SEQUENCE dbo.LoadSeq AS INT START WITH 1001 INCREMENT BY 1;
CREATE SEQUENCE dbo.InvoiceSeq AS INT START WITH 1 INCREMENT BY 1;
GO

CREATE TABLE dbo.Users (
  Id              UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
  Role            NVARCHAR(12)  NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN (N'driver', N'vendor', N'dispatcher')),
  FirstName       NVARCHAR(60)  NOT NULL,
  LastName        NVARCHAR(60)  NOT NULL,
  Email           NVARCHAR(160) NULL,
  Phone           NVARCHAR(20)  NULL,
  PasswordHash    NVARCHAR(200) NOT NULL DEFAULT N'',
  Kind            NVARCHAR(40)  NOT NULL DEFAULT N'',
  Business        NVARCHAR(120) NULL,
  State           NVARCHAR(60)  NOT NULL DEFAULT N'',
  City            NVARCHAR(60)  NOT NULL DEFAULT N'Berlin',
  ReturnCity      NVARCHAR(60)  NULL,
  Available       BIT           NOT NULL DEFAULT 0,ol
  Lat             FLOAT         NULL,
  Lon             FLOAT         NULL,
  Verify          NVARCHAR(12)  NOT NULL DEFAULT N'Unverified',
  Epoch           INT           NOT NULL DEFAULT 0,
  SupportAccess   BIT           NOT NULL DEFAULT 0,
  Rating          FLOAT         NOT NULL DEFAULT 5,
  TotalTrips      INT           NOT NULL DEFAULT 0,
  ExperienceYears INT           NOT NULL DEFAULT 0,
  LicenseNumber   NVARCHAR(30)  NULL,
  Address         NVARCHAR(200) NOT NULL DEFAULT N'',
  Joined          DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE UNIQUE INDEX UX_Users_Email ON dbo.Users(Email) WHERE Email IS NOT NULL;
CREATE UNIQUE INDEX UX_Users_Phone ON dbo.Users(Phone) WHERE Phone IS NOT NULL;

CREATE TABLE dbo.Vehicles (
  Id               UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Vehicles PRIMARY KEY,
  DriverId         UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Vehicles_Driver REFERENCES dbo.Users(Id),
  Plate            NVARCHAR(20)  NOT NULL,
  Model            NVARCHAR(60)  NOT NULL,
  Kind             NVARCHAR(40)  NOT NULL,
  Color            NVARCHAR(9)   NOT NULL,
  CapacityKg       INT NOT NULL,
  CapacityPallets  INT NOT NULL,
  VolumeM3         INT NOT NULL,
  OdometerKm       INT NOT NULL,
  OilDueKm         INT NOT NULL,
  TiresDueKm       INT NOT NULL,
  FuelPercent      INT NOT NULL,
  Status           NVARCHAR(12) NOT NULL DEFAULT N'Idle',   -- Idle | Loading | OnRoute | Maintenance
  Updated          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Loads (
  Id              NVARCHAR(12) NOT NULL CONSTRAINT PK_Loads PRIMARY KEY,   -- HS-1001
  VendorId        UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Loads_Vendor REFERENCES dbo.Users(Id),
  Vendor          NVARCHAR(120) NOT NULL,
  Origin          NVARCHAR(60)  NOT NULL,
  Dest            NVARCHAR(60)  NOT NULL,
  Cargo           NVARCHAR(40)  NOT NULL,
  Kg              INT NOT NULL,
  Status          NVARCHAR(12) NOT NULL DEFAULT N'Open',    -- Open | Booked | Delivered
  PickupAddress   NVARCHAR(200) NOT NULL,
  DeliveryAddress NVARCHAR(200) NOT NULL,
  Pallets         INT NOT NULL,
  VolumeM3        FLOAT NOT NULL,
  Fragile         BIT NOT NULL DEFAULT 0,
  Urgent          BIT NOT NULL DEFAULT 0,
  Notes           NVARCHAR(400) NULL,
  Created         DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Agreements (
  Id            UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Agreements PRIMARY KEY,
  LoadId        NVARCHAR(12) NOT NULL CONSTRAINT FK_Agreements_Load REFERENCES dbo.Loads(Id),
  DriverId      UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Agreements_Driver REFERENCES dbo.Users(Id),
  VendorId      UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Agreements_Vendor REFERENCES dbo.Users(Id),
  Price         DECIMAL(10,2) NOT NULL,
  ReturnRate    BIT NOT NULL DEFAULT 0,
  SignedBy      NVARCHAR(120) NOT NULL,
  Step          NVARCHAR(12) NOT NULL DEFAULT N'Accepted',  -- Accepted|PickedUp|InTransit|Arrived|Unloading|Delivered
  Progress      FLOAT NOT NULL DEFAULT 0,                   -- 0..1 while in transit
  Created       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
  Slot          DATETIME2 NULL,
  SlotConfirmed BIT NOT NULL DEFAULT 0,
  Eta           DATETIME2 NOT NULL,
  DelayMinutes  INT NOT NULL DEFAULT 0
);

CREATE TABLE dbo.TrackEvents (
  Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrackEvents PRIMARY KEY,
  AgreementId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Events_Agreement REFERENCES dbo.Agreements(Id),
  Title       NVARCHAR(120) NOT NULL,
  City        NVARCHAR(60)  NOT NULL,
  Lat         FLOAT NOT NULL,
  Lon         FLOAT NOT NULL,
  [Time]      DATETIME2 NOT NULL
);

CREATE TABLE dbo.Messages (
  Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Messages PRIMARY KEY,
  AgreementId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Messages_Agreement REFERENCES dbo.Agreements(Id),
  SenderId    UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Messages_Sender REFERENCES dbo.Users(Id),
  [Text]      NVARCHAR(1000) NOT NULL,
  Sent        DATETIME2 NOT NULL
);

CREATE TABLE dbo.Notifications (
  Id      UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
  UserId  UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Notifications_User REFERENCES dbo.Users(Id),
  [Text]  NVARCHAR(300) NOT NULL,
  Kind    NVARCHAR(12)  NOT NULL DEFAULT N'info',            -- info|load|booking|money|alert
  Link    NVARCHAR(120) NULL,
  [Read]  BIT NOT NULL DEFAULT 0,
  Created DATETIME2 NOT NULL
);

CREATE TABLE dbo.Invoices (
  Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Invoices PRIMARY KEY,
  Number      NVARCHAR(20) NOT NULL CONSTRAINT UQ_Invoices_Number UNIQUE,   -- INV-2026-0001
  AgreementId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Invoices_Agreement REFERENCES dbo.Agreements(Id),
  VendorId    UNIQUEIDENTIFIER NOT NULL,
  DriverId    UNIQUEIDENTIFIER NOT NULL,
  Net         DECIMAL(10,2) NOT NULL,
  Vat         DECIMAL(10,2) NOT NULL,
  Total       DECIMAL(10,2) NOT NULL,
  Status      NVARCHAR(8)  NOT NULL DEFAULT N'Sent',          -- Sent | Paid
  Issued      DATETIME2 NOT NULL,
  Due         DATETIME2 NOT NULL,
  PaidOn      DATETIME2 NULL
);

CREATE TABLE dbo.Reviews (
  Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Reviews PRIMARY KEY,
  AgreementId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Reviews_Agreement REFERENCES dbo.Agreements(Id),
  FromUserId  UNIQUEIDENTIFIER NOT NULL,
  ToUserId    UNIQUEIDENTIFIER NOT NULL,
  Stars       INT NOT NULL CONSTRAINT CK_Reviews_Stars CHECK (Stars BETWEEN 1 AND 5),
  Comment     NVARCHAR(400) NOT NULL DEFAULT N'',
  Created     DATETIME2 NOT NULL
);

CREATE TABLE dbo.Docs (
  Id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Docs PRIMARY KEY,
  UserId   UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Docs_User REFERENCES dbo.Users(Id),
  Type     NVARCHAR(60)  NOT NULL,
  FileName NVARCHAR(200) NOT NULL,
  Status   NVARCHAR(10)  NOT NULL DEFAULT N'Pending',         -- Pending | Approved
  Uploaded DATETIME2 NOT NULL
);

CREATE TABLE dbo.Mails (
  Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Mails PRIMARY KEY,
  AgreementId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Mails_Agreement REFERENCES dbo.Agreements(Id),
  ToAddress   NVARCHAR(160) NOT NULL,
  Subject     NVARCHAR(200) NOT NULL,
  Html        NVARCHAR(MAX) NOT NULL,
  Sent        DATETIME2 NOT NULL
);

/* helpful indexes for the queries the app runs most often */
CREATE INDEX IX_Loads_Status       ON dbo.Loads(Status);
CREATE INDEX IX_Agreements_Driver  ON dbo.Agreements(DriverId, Created);
CREATE INDEX IX_Agreements_Vendor  ON dbo.Agreements(VendorId, Created);
CREATE INDEX IX_Notifications_User ON dbo.Notifications(UserId, Created);
CREATE INDEX IX_Events_Agreement   ON dbo.TrackEvents(AgreementId, [Time]);
CREATE INDEX IX_Messages_Agreement ON dbo.Messages(AgreementId, Sent);
GO
PRINT 'HaulSyncDb is ready. Now run the Blazor app: it fills the tables with demo data on first start.';
