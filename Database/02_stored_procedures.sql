/* =====================================================================
   HAULSYNC - SQL Server Stored Procedures
   Run against HaulSyncDb (creates or updates all 5 stored procedures).
   ===================================================================== */
USE HaulSyncDb;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SignAgreement
    @AgreementId UNIQUEIDENTIFIER,
    @LoadId      NVARCHAR(12),
    @DriverId    UNIQUEIDENTIFIER,
    @VendorId    UNIQUEIDENTIFIER,
    @Price       DECIMAL(10,2),
    @ReturnRate  BIT,
    @SignedBy    NVARCHAR(120),
    @Created     DATETIME2,
    @Eta         DATETIME2,
    @EventId     UNIQUEIDENTIFIER,
    @EventTitle  NVARCHAR(120),
    @EventCity   NVARCHAR(60),
    @Lat         FLOAT,
    @Lon         FLOAT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        INSERT INTO dbo.Agreements(Id, LoadId, DriverId, VendorId, Price, ReturnRate, SignedBy, Step, Progress, Created, Slot, SlotConfirmed, Eta, DelayMinutes)
        VALUES(@AgreementId, @LoadId, @DriverId, @VendorId, @Price, @ReturnRate, @SignedBy, N'Accepted', 0, @Created, NULL, 0, @Eta, 0);

        UPDATE dbo.Loads SET Status = N'Booked' WHERE Id = @LoadId;
        UPDATE dbo.Vehicles SET Status = N'Loading', Updated = @Created WHERE DriverId = @DriverId;

        INSERT INTO dbo.TrackEvents(Id, AgreementId, Title, City, Lat, Lon, [Time])
        VALUES(@EventId, @AgreementId, @EventTitle, @EventCity, @Lat, @Lon, @Created);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_CompleteDelivery
    @AgreementId  UNIQUEIDENTIFIER,
    @LoadId       NVARCHAR(12),
    @DriverId     UNIQUEIDENTIFIER,
    @VendorId     UNIQUEIDENTIFIER,
    @DestCity     NVARCHAR(60),
    @DelayMinutes INT,
    @DistanceKm   INT,
    @EventId      UNIQUEIDENTIFIER,
    @EventTitle   NVARCHAR(120),
    @Lat          FLOAT,
    @Lon          FLOAT,
    @InvoiceId    UNIQUEIDENTIFIER,
    @InvoiceNum   NVARCHAR(20),
    @Net          DECIMAL(10,2),
    @Vat          DECIMAL(10,2),
    @Total        DECIMAL(10,2),
    @Now          DATETIME2,
    @Due          DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        UPDATE dbo.Agreements
        SET Step = N'Delivered', Progress = 1, DelayMinutes = @DelayMinutes
        WHERE Id = @AgreementId;

        UPDATE dbo.Loads SET Status = N'Delivered' WHERE Id = @LoadId;

        UPDATE dbo.Users
        SET City = @DestCity, Lat = NULL, Lon = NULL, TotalTrips = TotalTrips + 1
        WHERE Id = @DriverId;

        UPDATE dbo.Vehicles
        SET Status = N'Idle', OdometerKm = OdometerKm + @DistanceKm, Updated = @Now
        WHERE DriverId = @DriverId;

        INSERT INTO dbo.TrackEvents(Id, AgreementId, Title, City, Lat, Lon, [Time])
        VALUES(@EventId, @AgreementId, @EventTitle, @DestCity, @Lat, @Lon, @Now);

        INSERT INTO dbo.Invoices(Id, Number, AgreementId, VendorId, DriverId, Net, Vat, Total, Status, Issued, Due, PaidOn)
        VALUES(@InvoiceId, @InvoiceNum, @AgreementId, @VendorId, @DriverId, @Net, @Vat, @Total, N'Sent', @Now, @Due, NULL);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ApproveUserDocs
    @UserId  UNIQUEIDENTIFIER,
    @NoteId  UNIQUEIDENTIFIER,
    @Now     DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        UPDATE dbo.Users SET Verify = N'Approved' WHERE Id = @UserId;
        UPDATE dbo.Docs  SET Status = N'Approved' WHERE UserId = @UserId;

        INSERT INTO dbo.Notifications(Id, UserId, [Text], Kind, Link, [Read], Created)
        VALUES(@NoteId, @UserId, N'Your documents were approved by Dispatcher. Welcome aboard!', N'info', NULL, 0, @Now);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RejectUserDocs
    @UserId  UNIQUEIDENTIFIER,
    @NoteId  UNIQUEIDENTIFIER,
    @Reason  NVARCHAR(200),
    @Now     DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        UPDATE dbo.Users SET Verify = N'Rejected' WHERE Id = @UserId;
        UPDATE dbo.Docs  SET Status = N'Rejected' WHERE UserId = @UserId;

        INSERT INTO dbo.Notifications(Id, UserId, [Text], Kind, Link, [Read], Created)
        VALUES(@NoteId, @UserId, N'Document verification rejected: ' + @Reason, N'alert', N'/verify', 0, @Now);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_DashboardSummary
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*) FROM dbo.Loads WHERE Status = N'Open') AS OpenLoads,
        (SELECT COUNT(*) FROM dbo.Agreements WHERE Step <> N'Delivered') AS ActiveAgreements,
        (SELECT COUNT(*) FROM dbo.Agreements WHERE Step = N'Delivered') AS DeliveredAgreements,
        (SELECT COUNT(*) FROM dbo.Users WHERE Verify = N'Pending') AS PendingUsers,
        (SELECT ISNULL(SUM(Total), 0) FROM dbo.Invoices WHERE Status = N'Paid') AS PaidRevenue;
END;
GO
