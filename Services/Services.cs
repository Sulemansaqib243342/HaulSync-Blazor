using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using HaulSync.Data;
using HaulSync.Models;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace HaulSync.Services;

/// <summary>Broadcasts live state changes across all active Blazor Server tabs.</summary>
public class LiveBus
{
    public event Action? Changed;
    public void Publish() => Changed?.Invoke();
}

/// <summary>Who is logged in for this browser tab (kept in ProtectedSessionStorage, like sessionStorage in the HTML).</summary>
public class SessionState(ProtectedSessionStorage storage, Store store, IHttpContextAccessor httpContextAccessor)
{
    public User? Me { get; private set; }
    public event Action? Changed;
    public async Task RestoreAsync()
    {
        if (Me != null) return;
        try
        {
            var r = await storage.GetAsync<string>("hs.s");
            if (r.Success && Guid.TryParse(r.Value, out var id)) Me = store.UserById(id);
            else
            {
                var email = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email);
                if (!string.IsNullOrWhiteSpace(email))
                {
                    var u = store.UserByEmail(email);
                    if (u != null) { Me = u; await storage.SetAsync("hs.s", u.Id.ToString()); }
                }
            }
        }
        catch { /* storage not ready during prerender */ }
        Changed?.Invoke();
    }
    public async Task LoginAsync(User u) { Me = u; await storage.SetAsync("hs.s", u.Id.ToString()); Changed?.Invoke(); }
    public async Task LogoutAsync() { Me = null; await storage.DeleteAsync("hs.s"); Changed?.Invoke(); }
    public void Refresh() { if (Me != null) Me = store.UserById(Me.Id); Changed?.Invoke(); }
    public string Home => Me == null ? "/" : Me.Role == "dispatcher" ? "/dispatch" : Me.Verify != "Approved" ? "/verify" : Me.Role == "driver" ? "/driver" : "/vendor";
}

/// <summary>Finding trucks for loads and loads for trucks (MatchingService).</summary>
public class MatchingService(Store s)
{
    public (double Lat, double Lon)? Position(User u)
    {
        if (u.Lat != null && u.Lon != null) return (u.Lat.Value, u.Lon.Value);
        var c = Geo.Cities.FirstOrDefault(x => x.Name == u.City); return c == null ? null : (c.Lat, c.Lon);
    }
    public bool IsReturning(User d, Load l) => !string.IsNullOrEmpty(d.ReturnCity) && Geo.Miles(d.ReturnCity!, l.Dest) <= Geo.Radius;
    public int OfferFor(User d, Load l) { var mk = Geo.MarketPrice(l.Origin, l.Dest); return IsReturning(d, l) ? Geo.ReturnPrice(mk) : mk; }
    public double MilesToPickup(User d, Load l) { var p = Position(d); var o = Geo.C(l.Origin); return p == null ? 0 : Geo.MilesLL(p.Value.Lat, p.Value.Lon, o.Lat, o.Lon); }
    public bool HasActive(Guid driverId) => s.HasActiveAgreement(driverId);

    /// <summary>
    /// Weighted Smart Matching Score (0–100) for ranking drivers on a load:
    /// Proximity 40% + Driver Rating 35% + Return-Route Bonus 15% + Experience (Trips) 10%.
    /// </summary>
    public (int Score, string Reason) DriverScore(User d, double miles, bool returning)
    {
        var distScore = (1.0 - Math.Clamp(miles / Geo.Radius, 0, 1)) * 40.0;
        var ratingScore = Math.Clamp(d.Rating / 5.0, 0, 1) * 35.0;
        var returnScore = returning ? 15.0 : 0.0;
        var expScore = Math.Min(d.TotalTrips / 200.0, 1.0) * 10.0;
        var total = (int)Math.Round(distScore + ratingScore + returnScore + expScore);

        var reason = returning ? "Return route + discount"
            : miles <= 25 ? "Closest pickup"
            : d.Rating >= 4.7 ? "Top-rated driver"
            : "Balanced match";
        return (total, reason);
    }

    /// <summary>
    /// Priority score (0–100) for sorting open loads shown to a driver:
    /// Proximity 50% + Return-Route Bonus 30% + Urgent Load Bonus 20%.
    /// </summary>
    public int LoadScore(User d, Load l)
    {
        var miles = MilesToPickup(d, l);
        var distScore = (1.0 - Math.Clamp(miles / Geo.Radius, 0, 1)) * 50.0;
        var returnScore = IsReturning(d, l) ? 30.0 : 0.0;
        var urgentScore = l.Urgent ? 20.0 : 0.0;
        return (int)Math.Round(distScore + returnScore + urgentScore);
    }

    public List<TruckMatch> TrucksFor(Load l)
    {
        var o = Geo.C(l.Origin);
        var res = new List<TruckMatch>();
        foreach (var u in s.AvailableDrivers())
        {
            var p = Position(u); if (p == null) continue;
            var m = Geo.MilesLL(p.Value.Lat, p.Value.Lon, o.Lat, o.Lon); if (m > Geo.Radius) continue;
            var ret = IsReturning(u, l);
            var (score, reason) = DriverScore(u, m, ret);
            res.Add(new TruckMatch(u, m, ret, Geo.MarketPrice(l.Origin, l.Dest), OfferFor(u, l), score, reason));
        }
        return res.OrderByDescending(x => x.Score).ThenBy(x => x.Miles).ToList();
    }
    public List<Load> LoadsFor(User d, bool returnOnly = false)
    {
        var p = Position(d); if (p == null) return [];
        return s.OpenLoads().Where(l => { var o = Geo.C(l.Origin); return Geo.MilesLL(p.Value.Lat, p.Value.Lon, o.Lat, o.Lon) <= Geo.Radius; })
                .Where(l => !returnOnly || IsReturning(d, l))
                .OrderByDescending(l => LoadScore(d, l))
                .ThenBy(l => MilesToPickup(d, l))
                .ToList();
    }
}

/// <summary>Signing, progressing, chatting, rating and paying (AgreementService).</summary>
public class AgreementService(Store s, MatchingService m, LiveBus bus, IConfiguration cfg)
{
    public void Notify(Guid userId, string text, string kind = "info", string? link = null)
        => s.InsertNotification(new Notification { Id = Guid.NewGuid(), UserId = userId, Text = text, Kind = kind, Link = link, Created = DateTime.UtcNow });
    public void NotifyRole(string role, string text, string kind = "info", string? link = null)
    { foreach (var u in s.UsersByRole(role)) Notify(u.Id, text, kind, link); }
    public void AddEvent(Agreement a, string title, string city)
    { var c = Geo.Cities.FirstOrDefault(x => x.Name == city); s.InsertEvent(new TrackEvent { Id = Guid.NewGuid(), AgreementId = a.Id, Title = title, City = city, Lat = c?.Lat ?? 0, Lon = c?.Lon ?? 0, Time = DateTime.UtcNow }); }

    public Agreement? Sign(string loadId, Guid driverId, string signedBy)
    {
        var l = s.LoadById(loadId); var d = s.UserById(driverId);
        if (l == null || l.Status != "Open" || d == null || d.Role != "driver") return null;
        var vendor = s.UserById(l.VendorId)!;
        var a = new Agreement { Id = Guid.NewGuid(), LoadId = l.Id, DriverId = d.Id, VendorId = l.VendorId, Price = m.OfferFor(d, l), ReturnRate = m.IsReturning(d, l), SignedBy = signedBy,
            Step = "Accepted", Created = DateTime.UtcNow, Eta = DateTime.UtcNow.AddHours(Geo.Miles(l.Origin, l.Dest) / 45 + 1.5) };
        var city = Geo.Cities.FirstOrDefault(x => x.Name == l.Origin);
        var ev = new TrackEvent { Id = Guid.NewGuid(), AgreementId = a.Id, Title = "Agreement signed · " + l.Origin, City = l.Origin, Lat = city?.Lat ?? 0, Lon = city?.Lon ?? 0, Time = DateTime.UtcNow };
        s.SignAgreementProc(a, ev);
        Notify(l.VendorId, $"{d.FullName} accepted {l.Id} ({l.Origin} → {l.Dest})", "booking", "/orders/" + l.Id);
        Notify(d.Id, $"New job {l.Id}: {l.Origin} → {l.Dest}", "load", "/driver/job");
        NotifyRole("dispatcher", $"Booking {l.Id} needs a pickup slot", "alert", "/dispatch/bookings");
        var mail = EmailService.Build(a, l, d, vendor);
        s.InsertMail(mail);
        _ = EmailService.SendRealEmailAsync(cfg, mail, vendor.Email, d.Email);
        bus.Publish();
        return a;
    }

    public void Advance(Guid id)
    {
        var a = s.AgreementById(id); if (a == null || a.Step == "Delivered") return;
        a.Step = Geo.Steps[Geo.StepIdx(a.Step) + 1];
        var l = s.LoadById(a.LoadId)!; var d = s.UserById(a.DriverId)!; var v = s.VehicleOf(d.Id);
        if (a.Step == "InTransit") a.Progress = 0;
        var (title, city) = a.Step switch { "PickedUp" => ("Cargo picked up", l.Origin), "InTransit" => ("Departed, on the way", l.Origin), "Arrived" => ("Arrived at destination", l.Dest), "Unloading" => ("Unloading started", l.Dest), _ => ("Delivered and signed", l.Dest) };
        if (a.Step == "Delivered")
        {
            a.Progress = 1; a.DelayMinutes = Math.Max(0, (int)(DateTime.UtcNow - a.Eta).TotalMinutes);
            var distKm = (int)Math.Round(Geo.Miles(l.Origin, l.Dest) * 1.609);
            var cObj = Geo.Cities.FirstOrDefault(x => x.Name == l.Dest);
            var ev = new TrackEvent { Id = Guid.NewGuid(), AgreementId = a.Id, Title = title + " · " + city, City = city, Lat = cObj?.Lat ?? 0, Lon = cObj?.Lon ?? 0, Time = DateTime.UtcNow };
            var vat = Math.Round(a.Price * 19) / 100;
            var inv = new Invoice { Id = Guid.NewGuid(), Number = s.NextInvoiceNumber(), AgreementId = a.Id, VendorId = a.VendorId, DriverId = a.DriverId, Net = a.Price, Vat = vat, Total = a.Price + vat, Status = "Sent", Issued = DateTime.UtcNow, Due = DateTime.UtcNow.AddDays(14) };
            s.CompleteDeliveryProc(a, l.Dest, distKm, ev, inv);
            Notify(a.VendorId, l.Id + " was delivered. Invoice issued, please rate the driver.", "money", "/orders/" + l.Id);
            NotifyRole("dispatcher", $"{l.Id} delivered by {d.FullName}", "info", "/dispatch/bookings");
            bus.Publish();
            return;
        }
        AddEvent(a, title + " · " + city, city);
        if (v != null) { v.Status = a.Step == "PickedUp" ? "Loading" : "OnRoute"; v.Updated = DateTime.UtcNow; s.UpdateVehicle(v); }
        if (a.Step == "Arrived") Notify(a.VendorId, $"Your cargo {l.Id} arrived in {l.Dest}", "booking", "/shipment/" + a.Id);
        s.UpdateAgreement(a);
        bus.Publish();
    }

    /// <summary>One step of the "Simulate drive" button: move the truck 5% closer.</summary>
    public void Tick(Guid id)
    {
        var a = s.AgreementById(id); if (a == null || a.Step != "InTransit") return;
        a.Progress = Math.Min(1, a.Progress + .05);
        var l = s.LoadById(a.LoadId)!; var o = Geo.C(l.Origin); var t = Geo.C(l.Dest); var d = s.UserById(a.DriverId)!;
        d.Lat = o.Lat + (t.Lat - o.Lat) * a.Progress; d.Lon = o.Lon + (t.Lon - o.Lon) * a.Progress; s.UpdateUser(d);
        var v = s.VehicleOf(d.Id); if (v != null) { v.Updated = DateTime.UtcNow; s.UpdateVehicle(v); }
        s.UpdateAgreement(a);
        bus.Publish();
    }

    public void SetSlot(Guid id, DateTime? slot) { var a = s.AgreementById(id); if (a == null) return; a.Slot = slot?.ToUniversalTime(); a.SlotConfirmed = false; s.UpdateAgreement(a); }
    public void ConfirmSlot(Guid id)
    {
        var a = s.AgreementById(id); if (a?.Slot == null) return; a.SlotConfirmed = true; s.UpdateAgreement(a);
        var txt = "Pickup slot confirmed: " + Geo.DT(a.Slot.Value);
        Notify(a.DriverId, txt, "booking", "/driver/job"); Notify(a.VendorId, txt, "booking", "/shipment/" + a.Id);
        bus.Publish();
    }
    public void SendMessage(Guid agId, Guid senderId, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return; var a = s.AgreementById(agId); if (a == null) return;
        s.InsertMessage(new Message { Id = Guid.NewGuid(), AgreementId = agId, SenderId = senderId, Text = text.Trim(), Sent = DateTime.UtcNow });
        Notify(senderId == a.DriverId ? a.VendorId : a.DriverId, "New message from " + s.UserById(senderId)?.FullName, "info", "/shipment/" + a.Id);
        bus.Publish();
    }
    public void Rate(Guid agId, Guid fromUserId, int stars, string? comment)
    {
        var a = s.AgreementById(agId);
        if (a == null || a.Step != "Delivered" || s.HasReview(agId, fromUserId)) return;
        s.InsertReview(new Review { Id = Guid.NewGuid(), AgreementId = agId, FromUserId = fromUserId, ToUserId = a.DriverId, Stars = stars, Comment = (comment ?? "").Trim(), Created = DateTime.UtcNow });
        var d = s.UserById(a.DriverId)!; var avg = s.AverageRating(d.Id);
        if (avg != null) { d.Rating = Math.Round(avg.Value * 10) / 10; s.UpdateUser(d); }
        Notify(d.Id, $"You received a {stars}-star review", "info", "/driver");
        bus.Publish();
    }
    public void PayInvoice(Guid id)
    {
        var i = s.InvoiceById(id); if (i == null || i.Status == "Paid") return;
        s.MarkInvoicePaid(id); Notify(i.DriverId, $"Invoice {i.Number} was paid ({Geo.Eur(i.Total)})", "money", "/invoices");
        bus.Publish();
    }

    public void PlaceBid(string loadId, Guid driverId, decimal amount, string? note)
    {
        var l = s.LoadById(loadId); var d = s.UserById(driverId);
        if (l == null || l.Status != "Open" || d == null || amount <= 0) return;
        s.InsertBid(new Bid { Id = Guid.NewGuid(), LoadId = loadId, DriverId = driverId, Amount = amount, Note = (note ?? "").Trim(), Status = "Pending", Created = DateTime.UtcNow });
        Notify(l.VendorId, $"{d.FullName} placed a bid of {Geo.Eur(amount)} on {l.Id}", "booking", "/orders/" + l.Id);
        bus.Publish();
    }

    public Agreement? AcceptBid(Guid bidId, string signedBy)
    {
        var b = s.BidById(bidId); if (b == null || b.Status != "Pending") return null;
        var l = s.LoadById(b.LoadId); var d = s.UserById(b.DriverId);
        if (l == null || l.Status != "Open" || d == null) return null;
        var vendor = s.UserById(l.VendorId)!;
        var a = new Agreement { Id = Guid.NewGuid(), LoadId = l.Id, DriverId = d.Id, VendorId = l.VendorId, Price = b.Amount, ReturnRate = m.IsReturning(d, l), SignedBy = signedBy,
            Step = "Accepted", Created = DateTime.UtcNow, Eta = DateTime.UtcNow.AddHours(Geo.Miles(l.Origin, l.Dest) / 45 + 1.5) };
        var city = Geo.Cities.FirstOrDefault(x => x.Name == l.Origin);
        var ev = new TrackEvent { Id = Guid.NewGuid(), AgreementId = a.Id, Title = "Agreement signed (Bid) · " + l.Origin, City = l.Origin, Lat = city?.Lat ?? 0, Lon = city?.Lon ?? 0, Time = DateTime.UtcNow };
        s.SignAgreementProc(a, ev);
        s.SetBidStatus(b.Id, "Accepted");
        s.RejectOtherBids(l.Id, b.Id);
        Notify(d.Id, $"Your bid of {Geo.Eur(b.Amount)} on {l.Id} was accepted!", "booking", "/driver/job");
        NotifyRole("dispatcher", $"Booking {l.Id} needs a pickup slot", "alert", "/dispatch/bookings");
        var mail = EmailService.Build(a, l, d, vendor);
        s.InsertMail(mail);
        _ = EmailService.SendRealEmailAsync(cfg, mail, vendor.Email, d.Email);
        bus.Publish();
        return a;
    }

    public void RejectBid(Guid bidId)
    {
        var b = s.BidById(bidId); if (b == null || b.Status != "Pending") return;
        s.SetBidStatus(b.Id, "Rejected");
        Notify(b.DriverId, $"Your bid on {b.LoadId} was declined.", "info", "/driver/loads");
        bus.Publish();
    }

    public void SavePod(Guid agId, string? photo, string? signedBy)
    {
        s.SetPod(agId, photo, signedBy);
        bus.Publish();
    }
}

/// <summary>One-time 6-digit codes sent via SMTP email (valid for 5 minutes).</summary>
public class OtpService(IConfiguration cfg, ILogger<OtpService> log)
{
    private readonly ConcurrentDictionary<string, (string Code, DateTime Exp)> _codes = new();

    public static bool IsDemoEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        (email.Trim().EndsWith("@demo.haulsync.de", StringComparison.OrdinalIgnoreCase) ||
         email.Trim().Equals("dispatch@haulsync.de", StringComparison.OrdinalIgnoreCase));

    public async Task<(bool Ok, string? Error)> SendAsync(string key, string toEmail)
    {
        if (IsDemoEmail(toEmail))
        {
            _codes[key.Trim().ToLowerInvariant()] = ("123456", DateTime.UtcNow.AddMinutes(5));
            return (true, null);
        }

        var host = cfg["Smtp:Host"];
        var user = cfg["Smtp:User"];
        var pass = cfg["Smtp:Password"];
        var fromEmail = string.IsNullOrWhiteSpace(cfg["Smtp:FromEmail"]) ? user : cfg["Smtp:FromEmail"];
        var fromName = string.IsNullOrWhiteSpace(cfg["Smtp:FromName"]) ? "HAULSYNC" : cfg["Smtp:FromName"];
        var port = int.TryParse(cfg["Smtp:Port"], out var p) ? p : 587;
        var enableSsl = !bool.TryParse(cfg["Smtp:EnableSsl"], out var ssl) || ssl;

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass) || string.IsNullOrWhiteSpace(fromEmail))
            return (false, "Email SMTP is not configured in appsettings.json (Smtp:User / Smtp:Password).");

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        _codes[key.Trim().ToLowerInvariant()] = (code, DateTime.UtcNow.AddMinutes(5));

        try
        {
            using var msg = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = $"Your HAULSYNC verification code: {code}",
                Body = $"Your 6-digit HAULSYNC verification code is: {code}\n\nThis code expires in 5 minutes.",
                IsBodyHtml = false
            };
            msg.To.Add(toEmail.Trim());

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(user, pass),
                EnableSsl = enableSsl
            };
            await client.SendMailAsync(msg);
            return (true, null);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Failed to send OTP email to {Email}", toEmail);
            _codes.TryRemove(key.Trim().ToLowerInvariant(), out _);
            return (false, "Could not send verification email. Check your SMTP settings.");
        }
    }

    public bool Check(string id, string code)
    {
        var k = id.Trim().ToLowerInvariant();
        if (_codes.TryGetValue(k, out var o) && o.Exp > DateTime.UtcNow && o.Code == code.Trim())
        {
            _codes.TryRemove(k, out _);
            return true;
        }
        return false;
    }
}

/// <summary>Accounts: find, register, upload documents, approve (AccountService).</summary>
public class AccountService(Store s, AgreementService ag, LiveBus bus)
{
    private static readonly PasswordHasher<User> Hasher = new();

    public User? Find(string id)
    {
        id = id.Trim(); if (id.Contains('@')) return s.UserByEmail(id);
        var p = Geo.PhoneNorm(id); return p == null ? null : s.UserByPhone(p);
    }
    public User Create(string role, string first, string last, string? email, string phone, string kind, string state, string? password = null)
    {
        var u = new User { Id = Guid.NewGuid(), Role = role, FirstName = first, LastName = last, Email = string.IsNullOrWhiteSpace(email) ? null : email, Phone = phone, PasswordHash = "",
            Kind = kind, Business = role == "vendor" ? first + " " + last : null, State = state, City = "Berlin", Verify = "Unverified", Address = state, Joined = DateTime.UtcNow };
        u.PasswordHash = string.IsNullOrWhiteSpace(password) ? "oauth-or-otp" : Hasher.HashPassword(u, password);
        s.InsertUser(u);
        if (role == "driver") s.InsertVehicle(new Vehicle { Id = Guid.NewGuid(), DriverId = u.Id, Plate = "NEU-" + Random.Shared.Next(1000, 9999), Model = kind, Kind = kind, CapacityKg = 24000, CapacityPallets = 33, VolumeM3 = 82, OilDueKm = 15000, TiresDueKm = 40000, FuelPercent = 100, Updated = DateTime.UtcNow });
        ag.NotifyRole("dispatcher", $"New {role} registered: {first} {last}", "info", "/dispatch");
        return u;
    }
    public bool VerifyPassword(User u, string password)
    {
        if (string.IsNullOrWhiteSpace(u.PasswordHash) || u.PasswordHash is "pbkdf2-demo" or "oauth-or-otp" || string.IsNullOrEmpty(password)) return false;
        return Hasher.VerifyHashedPassword(u, u.PasswordHash, password) != PasswordVerificationResult.Failed;
    }
    public void SubmitDocuments(User u, IEnumerable<(string Type, string File)> docs)
    {
        var list = docs.ToList();
        foreach (var d in list) s.InsertDoc(new UserDoc { Id = Guid.NewGuid(), UserId = u.Id, Type = d.Type, FileName = d.File, Status = "Pending", Uploaded = DateTime.UtcNow });
        u.Verify = "Pending"; s.UpdateUser(u);
        ag.NotifyRole("dispatcher", $"{u.FullName} uploaded {list.Count} documents for approval", "alert", "/dispatch");
    }
    public void Approve(Guid id) { s.ApproveDocs(id); bus.Publish(); }
    public void Reject(Guid id, string reason = "Documents unclear or invalid. Please re-upload.") { s.RejectDocs(id, reason); bus.Publish(); }
}

/// <summary>Builds the booking confirmation e-mail that lands in the dispatcher inbox (stored in dbo.Mails).</summary>
public static class EmailService
{
    static string E(string? s) => System.Net.WebUtility.HtmlEncode(s ?? "");
    public static Mail Build(Agreement a, Load l, User d, User v)
    {
        var mk = Geo.MarketPrice(l.Origin, l.Dest); var saving = mk - (double)a.Price;
        string Row(string k, string val) => $"<tr><td style='padding:9px 0;border-top:1px solid #eee;color:#6b7280;width:110px'>{k}</td><td style='padding:9px 0;border-top:1px solid #eee'>{val}</td></tr>";
        var html = $"<div style='font-family:Arial,sans-serif;max-width:600px;color:#111'><div style='font-weight:800;font-size:20px;letter-spacing:1px;color:#2556e8'>HAULSYNC</div>" +
            $"<h2 style='margin:14px 0 6px'>Booking confirmed — {E(l.Id)}</h2><p>Hello dispatch team, a price was agreed on HAULSYNC. Please arrange the pickup slot and confirm with both parties.</p>" +
            $"<table width='100%' cellpadding='0' cellspacing='0' style='border-collapse:collapse'>" +
            Row("Route", $"<b>{E(l.Origin)} → {E(l.Dest)}</b> · {Math.Round(Geo.Miles(l.Origin, l.Dest))} mi") + Row("Cargo", $"{E(l.Cargo)}, {Geo.Num(l.Kg)} kg") +
            Row("Carrier", $"{E(d.FullName)} · {E(d.Kind)}") + Row("Shipper", E(v.Business ?? v.FullName)) +
            Row("Agreed price", $"<b>{Geo.Eur(a.Price)}</b>{(a.ReturnRate ? " (return rate)" : "")} <span style='color:#6b7280'>standard {Geo.Eur(mk)}{(saving > 0 ? " · saves " + Geo.Eur(saving) : "")}</span>") +
            "</table></div>";
        return new Mail { Id = Guid.NewGuid(), AgreementId = a.Id, ToAddress = "dispatch@haulsync.de", Subject = "Booking confirmed — " + l.Id, Html = html, Sent = DateTime.UtcNow };
    }

    public static async Task SendRealEmailAsync(IConfiguration cfg, Mail mail, params string?[] recipients)
    {
        var host = cfg["Smtp:Host"]; var user = cfg["Smtp:User"]; var pass = cfg["Smtp:Password"];
        var fromEmail = string.IsNullOrWhiteSpace(cfg["Smtp:FromEmail"]) ? user : cfg["Smtp:FromEmail"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass) || string.IsNullOrWhiteSpace(fromEmail)) return;
        var port = int.TryParse(cfg["Smtp:Port"], out var p) ? p : 587;
        var enableSsl = !bool.TryParse(cfg["Smtp:EnableSsl"], out var ssl) || ssl;

        foreach (var to in recipients.Where(r => !string.IsNullOrWhiteSpace(r) && !OtpService.IsDemoEmail(r)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                using var msg = new MailMessage { From = new MailAddress(fromEmail, "HAULSYNC"), Subject = mail.Subject, Body = mail.Html, IsBodyHtml = true };
                msg.To.Add(to!);
                using var client = new SmtpClient(host, port) { Credentials = new NetworkCredential(user, pass), EnableSsl = enableSsl };
                await client.SendMailAsync(msg);
            }
            catch { /* keep booking resilient even if SMTP fails */ }
        }
    }
}
