using HaulSync.Models;
using Microsoft.Data.SqlClient;
using static HaulSync.Data.Db;

namespace HaulSync.Data;

/// <summary>All SQL lives here. Every method is plain ADO.NET: SqlCommand + parameters + SqlDataReader.</summary>
public class Store(Db db)
{
    // ---------- row mappers ----------
    static User MapUser(SqlDataReader r) => new()
    {
        Id = r.G("Id"),
        Role = r.S("Role"),
        FirstName = r.S("FirstName"),
        LastName = r.S("LastName"),
        Email = r.SN("Email"),
        Phone = r.SN("Phone"),
        PasswordHash = r.S("PasswordHash"),
        Kind = r.S("Kind"),
        Business = r.SN("Business"),
        State = r.S("State"),
        City = r.S("City"),
        ReturnCity = r.SN("ReturnCity"),
        Available = r.B("Available"),
        Lat = r.DN("Lat"),
        Lon = r.DN("Lon"),
        Verify = r.S("Verify"),
        Epoch = r.I("Epoch"),
        SupportAccess = r.B("SupportAccess"),
        Rating = r.D("Rating"),
        TotalTrips = r.I("TotalTrips"),
        ExperienceYears = r.I("ExperienceYears"),
        LicenseNumber = r.SN("LicenseNumber"),
        Address = r.S("Address"),
        Joined = r.T("Joined")
    };
    static Vehicle MapVehicle(SqlDataReader r) => new()
    {
        Id = r.G("Id"),
        DriverId = r.G("DriverId"),
        Plate = r.S("Plate"),
        Model = r.S("Model"),
        Kind = r.S("Kind"),
        Color = r.S("Color"),
        CapacityKg = r.I("CapacityKg"),
        CapacityPallets = r.I("CapacityPallets"),
        VolumeM3 = r.I("VolumeM3"),
        OdometerKm = r.I("OdometerKm"),
        OilDueKm = r.I("OilDueKm"),
        TiresDueKm = r.I("TiresDueKm"),
        FuelPercent = r.I("FuelPercent"),
        Status = r.S("Status"),
        Updated = r.T("Updated")
    };
    static Load MapLoad(SqlDataReader r) => new()
    {
        Id = r.S("Id"),
        VendorId = r.G("VendorId"),
        Vendor = r.S("Vendor"),
        Origin = r.S("Origin"),
        Dest = r.S("Dest"),
        Cargo = r.S("Cargo"),
        Kg = r.I("Kg"),
        Status = r.S("Status"),
        PickupAddress = r.S("PickupAddress"),
        DeliveryAddress = r.S("DeliveryAddress"),
        Pallets = r.I("Pallets"),
        VolumeM3 = r.D("VolumeM3"),
        Fragile = r.B("Fragile"),
        Urgent = r.B("Urgent"),
        Notes = r.SN("Notes"),
        Created = r.T("Created")
    };
    static Agreement MapAg(SqlDataReader r) => new()
    {
        Id = r.G("Id"),
        LoadId = r.S("LoadId"),
        DriverId = r.G("DriverId"),
        VendorId = r.G("VendorId"),
        Price = r.M("Price"),
        ReturnRate = r.B("ReturnRate"),
        SignedBy = r.S("SignedBy"),
        Step = r.S("Step"),
        Progress = r.D("Progress"),
        Created = r.T("Created"),
        Slot = r.TN("Slot"),
        SlotConfirmed = r.B("SlotConfirmed"),
        Eta = r.T("Eta"),
        DelayMinutes = r.I("DelayMinutes"),
        PodPhoto = r.SN("PodPhoto"),
        PodSignedBy = r.SN("PodSignedBy")
    };
    static TrackEvent MapEv(SqlDataReader r) => new() { Id = r.G("Id"), AgreementId = r.G("AgreementId"), Title = r.S("Title"), City = r.S("City"), Lat = r.D("Lat"), Lon = r.D("Lon"), Time = r.T("Time") };
    static Message MapMsg(SqlDataReader r) => new() { Id = r.G("Id"), AgreementId = r.G("AgreementId"), SenderId = r.G("SenderId"), Text = r.S("Text"), Sent = r.T("Sent") };
    static Notification MapNote(SqlDataReader r) => new() { Id = r.G("Id"), UserId = r.G("UserId"), Text = r.S("Text"), Kind = r.S("Kind"), Link = r.SN("Link"), Read = r.B("Read"), Created = r.T("Created") };
    static Invoice MapInv(SqlDataReader r) => new() { Id = r.G("Id"), Number = r.S("Number"), AgreementId = r.G("AgreementId"), VendorId = r.G("VendorId"), DriverId = r.G("DriverId"), Net = r.M("Net"), Vat = r.M("Vat"), Total = r.M("Total"), Status = r.S("Status"), Issued = r.T("Issued"), Due = r.T("Due"), PaidOn = r.TN("PaidOn") };
    static Review MapRev(SqlDataReader r) => new() { Id = r.G("Id"), AgreementId = r.G("AgreementId"), FromUserId = r.G("FromUserId"), ToUserId = r.G("ToUserId"), Stars = r.I("Stars"), Comment = r.S("Comment"), Created = r.T("Created") };
    static Mail MapMail(SqlDataReader r) => new() { Id = r.G("Id"), AgreementId = r.G("AgreementId"), ToAddress = r.S("ToAddress"), Subject = r.S("Subject"), Html = r.S("Html"), Sent = r.T("Sent") };
    static UserDoc MapDoc(SqlDataReader r) => new() { Id = r.G("Id"), UserId = r.G("UserId"), Type = r.S("Type"), FileName = r.S("FileName"), Status = r.S("Status"), Uploaded = r.T("Uploaded") };
    static Bid MapBid(SqlDataReader r) => new() { Id = r.G("Id"), LoadId = r.S("LoadId"), DriverId = r.G("DriverId"), Amount = r.M("Amount"), Note = r.S("Note"), Status = r.S("Status"), Created = r.T("Created") };

    // ---------- users ----------
    public List<User> Users() => db.Query("SELECT * FROM dbo.Users", MapUser);
    public List<User> UsersByRole(string role) => db.Query("SELECT * FROM dbo.Users WHERE Role=@r", MapUser, P("@r", role));
    public List<User> AvailableDrivers() => db.Query(
        @"SELECT * FROM dbo.Users u
          WHERE u.Role=N'driver' AND u.Verify=N'Approved' AND u.Available=1
            AND NOT EXISTS (SELECT 1 FROM dbo.Agreements a WHERE a.DriverId=u.Id AND a.Step <> N'Delivered')",
        MapUser);
    public User? UserById(Guid id) => db.One("SELECT * FROM dbo.Users WHERE Id=@i", MapUser, P("@i", id));
    public User? UserByEmail(string email) => db.One("SELECT * FROM dbo.Users WHERE Email=@e", MapUser, P("@e", email.Trim()));
    public User? UserByPhone(string phone) => db.One("SELECT * FROM dbo.Users WHERE Phone=@p", MapUser, P("@p", phone));
    public User? Dispatcher() => db.One("SELECT TOP 1 * FROM dbo.Users WHERE Role=N'dispatcher'", MapUser);

    public void InsertUser(User u) => db.Exec(@"INSERT INTO dbo.Users(Id,Role,FirstName,LastName,Email,Phone,PasswordHash,Kind,Business,State,City,ReturnCity,Available,Lat,Lon,Verify,Epoch,SupportAccess,Rating,TotalTrips,ExperienceYears,LicenseNumber,Address,Joined)
        VALUES(@Id,@Role,@First,@Last,@Email,@Phone,@Pw,@Kind,@Biz,@State,@City,@Ret,@Av,@Lat,@Lon,@Verify,@Epoch,@Sup,@Rating,@Trips,@Yrs,@Lic,@Addr,@Joined)", UserParams(u));
    public void UpdateUser(User u) => db.Exec(@"UPDATE dbo.Users SET Role=@Role,FirstName=@First,LastName=@Last,Email=@Email,Phone=@Phone,PasswordHash=@Pw,Kind=@Kind,Business=@Biz,State=@State,City=@City,ReturnCity=@Ret,
        Available=@Av,Lat=@Lat,Lon=@Lon,Verify=@Verify,Epoch=@Epoch,SupportAccess=@Sup,Rating=@Rating,TotalTrips=@Trips,ExperienceYears=@Yrs,LicenseNumber=@Lic,Address=@Addr,Joined=@Joined WHERE Id=@Id", UserParams(u));
    static SqlParameter[] UserParams(User u) => [P("@Id", u.Id), P("@Role", u.Role), P("@First", u.FirstName), P("@Last", u.LastName), P("@Email", u.Email), P("@Phone", u.Phone), P("@Pw", u.PasswordHash),
        P("@Kind", u.Kind), P("@Biz", u.Business), P("@State", u.State), P("@City", u.City), P("@Ret", u.ReturnCity), P("@Av", u.Available), P("@Lat", u.Lat), P("@Lon", u.Lon), P("@Verify", u.Verify),
        P("@Epoch", u.Epoch), P("@Sup", u.SupportAccess), P("@Rating", u.Rating), P("@Trips", u.TotalTrips), P("@Yrs", u.ExperienceYears), P("@Lic", u.LicenseNumber), P("@Addr", u.Address), P("@Joined", u.Joined)];

    // ---------- vehicles ----------
    public List<Vehicle> Vehicles() => db.Query("SELECT * FROM dbo.Vehicles ORDER BY Plate", MapVehicle);
    public Vehicle? VehicleOf(Guid driverId) => db.One("SELECT * FROM dbo.Vehicles WHERE DriverId=@d", MapVehicle, P("@d", driverId));
    public void InsertVehicle(Vehicle v) => db.Exec(@"INSERT INTO dbo.Vehicles(Id,DriverId,Plate,Model,Kind,Color,CapacityKg,CapacityPallets,VolumeM3,OdometerKm,OilDueKm,TiresDueKm,FuelPercent,Status,Updated)
        VALUES(@Id,@D,@Pl,@M,@K,@C,@Kg,@Pa,@V,@O,@Oil,@T,@F,@S,@U)", VehParams(v));
    public void UpdateVehicle(Vehicle v) => db.Exec(@"UPDATE dbo.Vehicles SET Plate=@Pl,Model=@M,Kind=@K,Color=@C,CapacityKg=@Kg,CapacityPallets=@Pa,VolumeM3=@V,OdometerKm=@O,OilDueKm=@Oil,TiresDueKm=@T,FuelPercent=@F,Status=@S,Updated=@U WHERE Id=@Id", VehParams(v));
    static SqlParameter[] VehParams(Vehicle v) => [P("@Id", v.Id), P("@D", v.DriverId), P("@Pl", v.Plate), P("@M", v.Model), P("@K", v.Kind), P("@C", v.Color), P("@Kg", v.CapacityKg), P("@Pa", v.CapacityPallets),
        P("@V", v.VolumeM3), P("@O", v.OdometerKm), P("@Oil", v.OilDueKm), P("@T", v.TiresDueKm), P("@F", v.FuelPercent), P("@S", v.Status), P("@U", v.Updated)];

    // ---------- loads ----------
    public List<Load> Loads() => db.Query("SELECT * FROM dbo.Loads ORDER BY Created", MapLoad);
    public List<Load> OpenLoads() => db.Query("SELECT * FROM dbo.Loads WHERE Status=N'Open' ORDER BY Created", MapLoad);
    public Load? LoadById(string id) => db.One("SELECT * FROM dbo.Loads WHERE Id=@i", MapLoad, P("@i", id));
    public string NextLoadId() => "HS-" + NextSeq("dbo.LoadSeq", "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(Id, 4, 20) AS INT)), 1000) FROM dbo.Loads WHERE Id LIKE N'HS-%'", 1000);
    public void InsertLoad(Load l) => db.Exec(@"INSERT INTO dbo.Loads(Id,VendorId,Vendor,Origin,Dest,Cargo,Kg,Status,PickupAddress,DeliveryAddress,Pallets,VolumeM3,Fragile,Urgent,Notes,Created)
        VALUES(@Id,@V,@Ven,@O,@D,@C,@Kg,@S,@PA,@DA,@Pal,@Vol,@F,@U,@N,@Cr)", [P("@Id", l.Id), P("@V", l.VendorId), P("@Ven", l.Vendor), P("@O", l.Origin), P("@D", l.Dest), P("@C", l.Cargo), P("@Kg", l.Kg),
        P("@S", l.Status), P("@PA", l.PickupAddress), P("@DA", l.DeliveryAddress), P("@Pal", l.Pallets), P("@Vol", l.VolumeM3), P("@F", l.Fragile), P("@U", l.Urgent), P("@N", l.Notes), P("@Cr", l.Created)]);
    public void SetLoadStatus(string id, string status) => db.Exec("UPDATE dbo.Loads SET Status=@s WHERE Id=@i", P("@s", status), P("@i", id));

    // ---------- agreements ----------
    public List<Agreement> Agreements() => db.Query("SELECT * FROM dbo.Agreements ORDER BY Created", MapAg);
    public bool HasActiveAgreement(Guid driverId) => Convert.ToInt32(db.Scalar("SELECT COUNT(1) FROM dbo.Agreements WHERE DriverId=@d AND Step <> N'Delivered'", P("@d", driverId))) > 0;
    public Agreement? AgreementById(Guid id) => db.One("SELECT * FROM dbo.Agreements WHERE Id=@i", MapAg, P("@i", id));
    public Agreement? AgreementOfLoad(string loadId) => db.One("SELECT TOP 1 * FROM dbo.Agreements WHERE LoadId=@l", MapAg, P("@l", loadId));
    public void InsertAgreement(Agreement a) => db.Exec(@"INSERT INTO dbo.Agreements(Id,LoadId,DriverId,VendorId,Price,ReturnRate,SignedBy,Step,Progress,Created,Slot,SlotConfirmed,Eta,DelayMinutes)
        VALUES(@Id,@L,@D,@V,@P,@R,@Sb,@St,@Pr,@C,@Sl,@Sc,@E,@Dm)", AgParams(a));
    public void UpdateAgreement(Agreement a) => db.Exec("UPDATE dbo.Agreements SET Price=@P,ReturnRate=@R,Step=@St,Progress=@Pr,Slot=@Sl,SlotConfirmed=@Sc,Eta=@E,DelayMinutes=@Dm WHERE Id=@Id", AgParams(a));
    public void SetPod(Guid agId, string? photo, string? signedBy) => db.Exec("UPDATE dbo.Agreements SET PodPhoto=@p, PodSignedBy=@s WHERE Id=@i", P("@p", photo), P("@s", signedBy), P("@i", agId));
    static SqlParameter[] AgParams(Agreement a) => [P("@Id", a.Id), P("@L", a.LoadId), P("@D", a.DriverId), P("@V", a.VendorId), P("@P", a.Price), P("@R", a.ReturnRate), P("@Sb", a.SignedBy),
        P("@St", a.Step), P("@Pr", a.Progress), P("@C", a.Created), P("@Sl", a.Slot), P("@Sc", a.SlotConfirmed), P("@E", a.Eta), P("@Dm", a.DelayMinutes)];

    // ---------- events, messages, notifications ----------
    public List<TrackEvent> EventsOf(Guid agId) => db.Query("SELECT * FROM dbo.TrackEvents WHERE AgreementId=@a ORDER BY [Time]", MapEv, P("@a", agId));
    public void InsertEvent(TrackEvent e) => db.Exec("INSERT INTO dbo.TrackEvents(Id,AgreementId,Title,City,Lat,Lon,[Time]) VALUES(@I,@A,@T,@C,@La,@Lo,@Ti)",
        P("@I", e.Id), P("@A", e.AgreementId), P("@T", e.Title), P("@C", e.City), P("@La", e.Lat), P("@Lo", e.Lon), P("@Ti", e.Time));

    public List<Message> MessagesOf(Guid agId) => db.Query("SELECT * FROM dbo.Messages WHERE AgreementId=@a ORDER BY Sent", MapMsg, P("@a", agId));
    public void InsertMessage(Message m) => db.Exec("INSERT INTO dbo.Messages(Id,AgreementId,SenderId,[Text],Sent) VALUES(@I,@A,@S,@T,@D)",
        P("@I", m.Id), P("@A", m.AgreementId), P("@S", m.SenderId), P("@T", m.Text), P("@D", m.Sent));

    public List<Notification> NotificationsOf(Guid userId) => db.Query("SELECT * FROM dbo.Notifications WHERE UserId=@u ORDER BY Created DESC", MapNote, P("@u", userId));
    public void InsertNotification(Notification n) => db.Exec("INSERT INTO dbo.Notifications(Id,UserId,[Text],Kind,Link,[Read],Created) VALUES(@I,@U,@T,@K,@L,@R,@C)",
        P("@I", n.Id), P("@U", n.UserId), P("@T", n.Text), P("@K", n.Kind), P("@L", n.Link), P("@R", n.Read), P("@C", n.Created));
    public void MarkAllRead(Guid userId) => db.Exec("UPDATE dbo.Notifications SET [Read]=1 WHERE UserId=@u", P("@u", userId));

    // ---------- invoices, reviews, docs, mails ----------
    public List<Invoice> Invoices() => db.Query("SELECT * FROM dbo.Invoices ORDER BY Issued DESC", MapInv);
    public Invoice? InvoiceById(Guid id) => db.One("SELECT * FROM dbo.Invoices WHERE Id=@i", MapInv, P("@i", id));
    public string NextInvoiceNumber()
    {
        var y = DateTime.UtcNow.Year;
        var n = NextSeq("dbo.InvoiceSeq", $"SELECT ISNULL(MAX(TRY_CAST(RIGHT(Number, 4) AS INT)), 0) FROM dbo.Invoices WHERE Number LIKE N'INV-{y}-%'", 0);
        return $"INV-{y}-{n:0000}";
    }
    public void InsertInvoice(Invoice i) => db.Exec("INSERT INTO dbo.Invoices(Id,Number,AgreementId,VendorId,DriverId,Net,Vat,Total,Status,Issued,Due,PaidOn) VALUES(@I,@N,@A,@V,@D,@Ne,@Va,@To,@S,@Is,@Du,@Pa)",
        P("@I", i.Id), P("@N", i.Number), P("@A", i.AgreementId), P("@V", i.VendorId), P("@D", i.DriverId), P("@Ne", i.Net), P("@Va", i.Vat), P("@To", i.Total), P("@S", i.Status), P("@Is", i.Issued), P("@Du", i.Due), P("@Pa", i.PaidOn));
    public void MarkInvoicePaid(Guid id) => db.Exec("UPDATE dbo.Invoices SET Status=N'Paid', PaidOn=@t WHERE Id=@i", P("@t", DateTime.UtcNow), P("@i", id));

    public List<Review> Reviews() => db.Query("SELECT * FROM dbo.Reviews ORDER BY Created DESC", MapRev);
    public bool HasReview(Guid agId, Guid fromUserId) => Convert.ToInt32(db.Scalar("SELECT COUNT(1) FROM dbo.Reviews WHERE AgreementId=@a AND FromUserId=@f", P("@a", agId), P("@f", fromUserId))) > 0;
    public double? AverageRating(Guid driverId) { var v = db.Scalar("SELECT AVG(CAST(Stars AS FLOAT)) FROM dbo.Reviews WHERE ToUserId=@t", P("@t", driverId)); return v == null ? null : Convert.ToDouble(v); }
    public void InsertReview(Review r) => db.Exec("INSERT INTO dbo.Reviews(Id,AgreementId,FromUserId,ToUserId,Stars,Comment,Created) VALUES(@I,@A,@F,@T,@S,@C,@D)",
        P("@I", r.Id), P("@A", r.AgreementId), P("@F", r.FromUserId), P("@T", r.ToUserId), P("@S", r.Stars), P("@C", r.Comment), P("@D", r.Created));

    public List<UserDoc> DocsOf(Guid userId) => db.Query("SELECT * FROM dbo.Docs WHERE UserId=@u ORDER BY Uploaded DESC", MapDoc, P("@u", userId));
    public void InsertDoc(UserDoc d) => db.Exec("INSERT INTO dbo.Docs(Id,UserId,Type,FileName,Status,Uploaded) VALUES(@I,@U,@T,@F,@S,@D)",
        P("@I", d.Id), P("@U", d.UserId), P("@T", d.Type), P("@F", d.FileName), P("@S", d.Status), P("@D", d.Uploaded));
    public void ApproveDocs(Guid userId) => db.ExecProc("dbo.sp_ApproveUserDocs", P("@UserId", userId), P("@NoteId", Guid.NewGuid()), P("@Now", DateTime.UtcNow));
    public void RejectDocs(Guid userId, string reason) => db.ExecProc("dbo.sp_RejectUserDocs", P("@UserId", userId), P("@NoteId", Guid.NewGuid()), P("@Reason", reason), P("@Now", DateTime.UtcNow));

    public void SignAgreementProc(Agreement a, TrackEvent ev) => db.ExecProc("dbo.sp_SignAgreement",
        P("@AgreementId", a.Id), P("@LoadId", a.LoadId), P("@DriverId", a.DriverId), P("@VendorId", a.VendorId),
        P("@Price", a.Price), P("@ReturnRate", a.ReturnRate), P("@SignedBy", a.SignedBy), P("@Created", a.Created),
        P("@Eta", a.Eta), P("@EventId", ev.Id), P("@EventTitle", ev.Title), P("@EventCity", ev.City), P("@Lat", ev.Lat), P("@Lon", ev.Lon));

    public void CompleteDeliveryProc(Agreement a, string destCity, int distanceKm, TrackEvent ev, Invoice inv) => db.ExecProc("dbo.sp_CompleteDelivery",
        P("@AgreementId", a.Id), P("@LoadId", a.LoadId), P("@DriverId", a.DriverId), P("@VendorId", a.VendorId),
        P("@DestCity", destCity), P("@DelayMinutes", a.DelayMinutes), P("@DistanceKm", distanceKm),
        P("@EventId", ev.Id), P("@EventTitle", ev.Title), P("@Lat", ev.Lat), P("@Lon", ev.Lon),
        P("@InvoiceId", inv.Id), P("@InvoiceNum", inv.Number), P("@Net", inv.Net), P("@Vat", inv.Vat), P("@Total", inv.Total),
        P("@Now", inv.Issued), P("@Due", inv.Due));

    public (int OpenLoads, int ActiveAgreements, int DeliveredAgreements, int PendingUsers, decimal PaidRevenue) DashboardSummary()
        => db.QueryProc("dbo.sp_DashboardSummary", r => (r.I("OpenLoads"), r.I("ActiveAgreements"), r.I("DeliveredAgreements"), r.I("PendingUsers"), r.M("PaidRevenue"))).FirstOrDefault();

    // ---------- bids ----------
    public List<Bid> BidsOfLoad(string loadId) => db.Query("SELECT * FROM dbo.Bids WHERE LoadId=@l ORDER BY Created DESC", MapBid, P("@l", loadId));
    public List<Bid> BidsOfDriver(Guid driverId) => db.Query("SELECT * FROM dbo.Bids WHERE DriverId=@d ORDER BY Created DESC", MapBid, P("@d", driverId));
    public Bid? BidById(Guid id) => db.One("SELECT * FROM dbo.Bids WHERE Id=@i", MapBid, P("@i", id));
    public void InsertBid(Bid b) => db.Exec("INSERT INTO dbo.Bids(Id,LoadId,DriverId,Amount,Note,Status,Created) VALUES(@I,@L,@D,@A,@N,@S,@C)",
        P("@I", b.Id), P("@L", b.LoadId), P("@D", b.DriverId), P("@A", b.Amount), P("@N", b.Note), P("@S", b.Status), P("@C", b.Created));
    public void SetBidStatus(Guid id, string status) => db.Exec("UPDATE dbo.Bids SET Status=@s WHERE Id=@i", P("@s", status), P("@i", id));
    public void RejectOtherBids(string loadId, Guid acceptedBidId) => db.Exec("UPDATE dbo.Bids SET Status=N'Rejected' WHERE LoadId=@l AND Id<>@i AND Status=N'Pending'", P("@l", loadId), P("@i", acceptedBidId));

    public List<Mail> Mails() => db.Query("SELECT * FROM dbo.Mails ORDER BY Sent DESC", MapMail);
    public void InsertMail(Mail m) => db.Exec("INSERT INTO dbo.Mails(Id,AgreementId,ToAddress,Subject,Html,Sent) VALUES(@I,@A,@T,@S,@H,@D)",
        P("@I", m.Id), P("@A", m.AgreementId), P("@T", m.ToAddress), P("@S", m.Subject), P("@H", m.Html), P("@D", m.Sent));

    private static readonly object _seqLock = new();
    private int NextSeq(string seqName, string maxSql, int defaultBase)
    {
        lock (_seqLock)
        {
            var exists = Convert.ToInt32(db.Scalar("SELECT CASE WHEN OBJECT_ID(@s, N'SO') IS NULL THEN 0 ELSE 1 END", P("@s", seqName))) == 1;
            var maxVal = Math.Max(defaultBase, Convert.ToInt32(db.Scalar(maxSql)));
            if (!exists)
            {
                db.Exec($"CREATE SEQUENCE {seqName} AS INT START WITH {maxVal + 1} INCREMENT BY 1;");
            }
            else
            {
                var cur = db.Scalar("SELECT CAST(current_value AS BIGINT) FROM sys.sequences WHERE object_id = OBJECT_ID(@s, N'SO')", P("@s", seqName));
                var isUsed = Convert.ToBoolean(db.Scalar("SELECT is_value_used FROM sys.sequences WHERE object_id = OBJECT_ID(@s, N'SO')", P("@s", seqName)) ?? false);
                var curVal = cur == null ? defaultBase : Convert.ToInt64(cur);
                if ((!isUsed && curVal <= maxVal) || (isUsed && curVal < maxVal))
                    db.Exec($"ALTER SEQUENCE {seqName} RESTART WITH {maxVal + 1};");
            }
            return Convert.ToInt32(db.Scalar($"SELECT NEXT VALUE FOR {seqName};"));
        }
    }
}