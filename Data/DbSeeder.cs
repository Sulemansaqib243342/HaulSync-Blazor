using HaulSync.Models;
using HaulSync.Services;

namespace HaulSync.Data;

/// <summary>Fills the empty tables with demo data on first start (port of seed() from the HTML file).</summary>
public static class DbSeeder
{
    // same tiny random generator as the HTML version, so the demo data is identical every time
    sealed class Rng(uint seed)
    {
        uint a = seed;
        public double Next() { a += 0x6D2B79F5; uint t = a; t = (t ^ (t >> 15)) * (1 | t); t = (t + ((t ^ (t >> 7)) * (61 | t))) ^ t; return (t ^ (t >> 14)) / 4294967296.0; }
        public int Range(int lo, int hi) => lo + (int)Math.Floor(Next() * (hi - lo));
    }

    public static void EnsureSeeded(Db db)
    {
        if (Convert.ToInt32(db.Scalar("SELECT COUNT(*) FROM dbo.Users")) > 0) return;
        var s = new Store(db); var match = new MatchingService(s); var R = new Rng(42); var now = DateTime.UtcNow;
        string[] zip = Geo.Cities.Select(c => c.Zip).ToArray();
        string Zip(string city) => Geo.C(city).Zip;

        User Person(string role, string f, string l, string email, string phone, string kind, string city, string state, string? ret = null, string? biz = null, double rating = 5, int trips = 0, int yrs = 0, bool avail = false)
            => new() { Id = Guid.NewGuid(), Role = role, FirstName = f, LastName = l, Email = email, Phone = phone, Kind = kind, Business = biz, State = state, City = city, ReturnCity = ret, Available = avail,
                Verify = "Approved", Rating = rating, TotalTrips = trips, ExperienceYears = yrs, LicenseNumber = role == "driver" ? "DE-" + R.Range(100000, 999999) : null, Address = Zip(city) + " " + city, Joined = now.AddDays(-400) };

        // name, last, email, phone, kind, city, state, returnCity, rating, trips, years, model, plate, color, capKg, pallets, m3
        object?[][] drv =
        [
            ["Klaus","Berger","driver@demo.haulsync.de","+491511110001","Reefer 40t","Berlin","Berlin",null,4.8,212,11,"Scania R500","B-KB 4567","#f97316",24000,33,82],
            ["Lena","Fischer","lena@demo.haulsync.de","+491521110003","Curtainsider","Berlin","Berlin","München",4.9,168,8,"Volvo FH 460","B-LF 2210","#e5e7eb",25000,33,86],
            ["Mehmet","Kaya","mehmet@demo.haulsync.de","+491701110004","Flatbed","Hamburg","Hamburg",null,4.6,144,9,"MAN TGX 18.510","HH-MK 7781","#15803d",26000,30,78],
            ["Anna","Vogel","anna@demo.haulsync.de","+491571110005","Box truck","Leipzig","Sachsen","Nürnberg",4.7,131,6,"DAF XF 480","L-AV 3342","#1d4ed8",22000,33,80],
            ["Jonas","Weber","jonas@demo.haulsync.de","+491511110006","Tanker","Köln","Nordrhein-Westfalen","Frankfurt",4.5,97,5,"Mercedes Actros 1845","K-JW 9156","#dc2626",28000,0,60],
            ["Sven","Krüger","sven@demo.haulsync.de","+491521110007","Box truck","Dresden","Sachsen",null,4.4,76,4,"Iveco S-Way","DD-SK 6620","#f97316",21000,30,74],
            ["Sophie","Wagner","sophie@demo.haulsync.de","+491731110008","Curtainsider","München","Bayern",null,4.9,189,10,"Renault T 480","M-SW 1475","#e5e7eb",25000,33,84],
            ["Tobias","Neumann","tobias@demo.haulsync.de","+491601110009","Reefer 40t","Hannover","Niedersachsen",null,4.7,120,7,"Volvo FH16","H-TN 5093","#1d4ed8",24000,33,82],
        ];
        var drivers = new List<User>(); var vehicles = new List<Vehicle>();
        foreach (var d in drv)
        {
            var u = Person("driver", (string)d[0]!, (string)d[1]!, (string)d[2]!, (string)d[3]!, (string)d[4]!, (string)d[5]!, (string)d[6]!, (string?)d[7], null, (double)d[8]!, (int)d[9]!, (int)d[10]!, true);
            s.InsertUser(u); drivers.Add(u);
            var v = new Vehicle { Id = Guid.NewGuid(), DriverId = u.Id, Plate = (string)d[12]!, Model = (string)d[11]!, Kind = (string)d[4]!, Color = (string)d[13]!, CapacityKg = (int)d[14]!, CapacityPallets = (int)d[15]!, VolumeM3 = (int)d[16]!,
                OdometerKm = R.Range(40000, 420000), OilDueKm = R.Range(800, 14000), TiresDueKm = R.Range(1500, 38000), FuelPercent = R.Range(35, 95), Status = "Idle", Updated = now.AddMinutes(-R.Range(2, 90)) };
            vehicles.Add(v);
        }
        var vendors = new[]
        {
            Person("vendor","Greta","Hoffmann","vendor@demo.haulsync.de","+491601110002","Pallets","Berlin","Berlin",null,"Nordlicht Logistik GmbH",5,64),
            Person("vendor","Felix","Braun","franken@demo.haulsync.de","+491701110010","Machinery","Nürnberg","Bayern",null,"Franken Möbelwerke",5,41),
            Person("vendor","Nina","Schulz","rhein@demo.haulsync.de","+491511110011","Beverages","Köln","Nordrhein-Westfalen",null,"Rhein Getränke GmbH",5,38),
        };
        var dispatcher = Person("dispatcher", "Dana", "Richter", "dispatch@haulsync.de", "+491511110099", "", "Berlin", "Berlin");
        foreach (var v in vendors) s.InsertUser(v); s.InsertUser(dispatcher);

        // verification documents
        foreach (var u in drivers.Concat(vendors))
        {
            var types = u.Role == "driver" ? new[] { "ID card", "Proof of address", "Photos of your truck", "Profile picture" } : new[] { "Business registration", "Legal document", "ID card of the owner", "Photos of your business" };
            foreach (var t in types) s.InsertDoc(new UserDoc { Id = Guid.NewGuid(), UserId = u.Id, Type = t, FileName = t.Replace(' ', '_') + "_" + u.LastName + ".pdf", Status = "Approved", Uploaded = u.Joined.AddDays(1) });
        }

        string[][] pairs = [["Berlin","München"],["Leipzig","Köln"],["Hamburg","Frankfurt"],["Dresden","Stuttgart"],["Hannover","Düsseldorf"],["München","Berlin"],["Köln","Hamburg"],["Frankfurt","Dresden"],["Bremen","Dortmund"],["Nürnberg","Berlin"],["Stuttgart","Hamburg"],["Kassel","München"],["Magdeburg","Köln"],["Würzburg","Leipzig"],["Dortmund","Berlin"],["Hamburg","Köln"],["München","Frankfurt"],["Leipzig","Hannover"],["Berlin","Dresden"],["Köln","Stuttgart"],["Frankfurt","Nürnberg"],["Bremen","Hamburg"],["Düsseldorf","Leipzig"],["Stuttgart","München"],["Hannover","Kassel"],["Dresden","Berlin"],["Köln","Düsseldorf"],["Nürnberg","Würzburg"]];
        string[] cargo = ["Pallets","Machinery","Food (chilled)","Auto parts","Retail goods","Beverages","Electronics","Steel coils"];
        string[] streets = ["Hauptstraße","Industrieweg","Hafenstraße","Bahnhofstraße","Lindenallee","Gewerbering","Marktplatz","Am Güterbahnhof"];
        string Addr(string c) => streets[R.Range(0, streets.Length)] + " " + R.Range(1, 140) + ", " + Zip(c) + " " + c;
        var loads = new List<Load>();
        for (int i = 0; i < pairs.Length; i++)
        {
            var v = vendors[i % 3]; var c = cargo[i % 8]; int kg = R.Range(30, 190) * 100; int pal = Math.Max(1, (int)Math.Ceiling(kg / 650.0));
            var l = new Load { Id = "HS-" + (1001 + i), VendorId = v.Id, Vendor = v.Business!, Origin = pairs[i][0], Dest = pairs[i][1], Cargo = c, Kg = kg, Status = "Open", PickupAddress = Addr(pairs[i][0]), DeliveryAddress = Addr(pairs[i][1]),
                Pallets = pal, VolumeM3 = Math.Round(pal * 2.2, 1), Fragile = c is "Electronics" or "Machinery", Urgent = i % 7 == 0, Notes = i % 5 == 0 ? "Call the dock 30 minutes before arrival." : null, Created = now.AddDays(-14).AddHours(i * 9) };
            loads.Add(l);
        }
        string[] steps = ["Delivered","Delivered","Delivered","Delivered","Delivered","Delivered","Delivered","Delivered","InTransit","InTransit","Unloading","PickedUp","Accepted","Arrived"];
        int[] hoursAgo = [310,262,214,168,140,96,70,46,9,7,12,4,2,11];
        string[] comments = ["Smooth pickup and on time.","Very professional, cargo arrived intact.","Good communication all the way.","A little late but kept us informed.","Great driver, will book again."];
        string[] titles = ["Agreement signed","Cargo picked up","Departed, on the way","Arrived at destination","Unloading started","Delivered and signed"];
        var ags = new List<Agreement>(); int invN = 0;
        for (int i = 0; i < steps.Length; i++)
        {
            var st = steps[i]; var l = loads[i]; var d = drivers[i % 6]; var vend = vendors.First(x => x.Id == l.VendorId); var created = now.AddHours(-hoursAgo[i]);
            bool ret = match.IsReturning(d, l);
            var a = new Agreement { Id = Guid.NewGuid(), LoadId = l.Id, DriverId = d.Id, VendorId = l.VendorId, Price = match.OfferFor(d, l), ReturnRate = ret, SignedBy = vend.FullName, Step = st,
                Progress = st == "InTransit" ? (i == 8 ? .35 : .7) : st is "Delivered" or "Arrived" or "Unloading" ? 1 : 0, Created = created,
                Slot = st == "Delivered" || i % 2 == 0 ? created.AddHours(1) : null, SlotConfirmed = st == "Delivered" || i % 4 == 0,
                Eta = created.AddHours(Geo.Miles(l.Origin, l.Dest) / 45 + 1.5), DelayMinutes = st == "Delivered" ? (R.Range(0, 10) < 8 ? R.Range(0, 12) : R.Range(20, 55)) : 0 };
            ags.Add(a); l.Status = st == "Delivered" ? "Delivered" : "Booked";
        }
        foreach (var l in loads) s.InsertLoad(l);
        var veh = vehicles.ToDictionary(v => v.DriverId);
        for (int i = 0; i < ags.Count; i++)
        {
            var a = ags[i]; var l = loads[i]; var st = a.Step; s.InsertAgreement(a);
            for (int k = 0; k <= Geo.StepIdx(st); k++) { var city = k <= 1 ? l.Origin : l.Dest; var c = Geo.C(city); s.InsertEvent(new TrackEvent { Id = Guid.NewGuid(), AgreementId = a.Id, Title = titles[k] + " · " + city, City = city, Lat = c.Lat, Lon = c.Lon, Time = a.Created.AddHours(k * 3) }); }
            if (st == "Delivered")
            {
                invN++; var vat = Math.Round(a.Price * 19) / 100; var issued = a.Created.AddDays(2);
                s.InsertInvoice(new Invoice { Id = Guid.NewGuid(), Number = $"INV-{now.Year}-{invN:0000}", AgreementId = a.Id, VendorId = a.VendorId, DriverId = a.DriverId, Net = a.Price, Vat = vat, Total = a.Price + vat,
                    Status = invN <= 5 ? "Paid" : "Sent", Issued = issued, Due = issued.AddDays(14), PaidOn = invN <= 5 ? issued.AddDays(4) : null });
                s.InsertReview(new Review { Id = Guid.NewGuid(), AgreementId = a.Id, FromUserId = a.VendorId, ToUserId = a.DriverId, Stars = R.Range(4, 6), Comment = comments[i % 5], Created = a.Created.AddDays(3) });
            }
            else veh[a.DriverId].Status = st is "Accepted" or "PickedUp" ? "Loading" : "OnRoute";
        }
        veh[drivers[7].Id].Status = "Maintenance";
        foreach (var v in vehicles) s.InsertVehicle(v);

        // chat messages on the first two in-transit jobs
        foreach (var a in ags.Where(a => a.Step == "InTransit").Take(2))
        {
            var t0 = now.AddMinutes(-80);
            void Msg(Guid sender, string text, int min) => s.InsertMessage(new Message { Id = Guid.NewGuid(), AgreementId = a.Id, SenderId = sender, Text = text, Sent = t0.AddMinutes(min) });
            Msg(a.VendorId, "Hi, please call the dock 30 minutes before you arrive.", 0); Msg(a.DriverId, "Will do. Currently on schedule, traffic is light.", 6); Msg(dispatcher.Id, "Pickup slot confirmed for tomorrow 08:00.", 20);
        }
        // driver ratings = average of their reviews
        foreach (var u in drivers) { var rv = s.Reviews().Where(r => r.ToUserId == u.Id).ToList(); if (rv.Count > 0) { u.Rating = Math.Round(rv.Average(r => r.Stars) * 10) / 10; s.UpdateUser(u); } }

        void Note(Guid uid, string text, string kind, string link, TimeSpan ago, bool read = false)
            => s.InsertNotification(new Notification { Id = Guid.NewGuid(), UserId = uid, Text = text, Kind = kind, Link = link, Read = read, Created = now - ago });
        foreach (var d in drivers.Take(4)) { Note(d.Id, "New loads match within 150 miles of " + d.City, "load", "/driver/loads", TimeSpan.FromMinutes(25)); Note(d.Id, "Your pickup slot was confirmed by dispatch", "booking", "/driver/job", TimeSpan.FromHours(3), true); }
        foreach (var v in vendors) { Note(v.Id, "A truck was assigned to your shipment", "booking", "/orders", TimeSpan.FromHours(2)); Note(v.Id, $"Invoice INV-{now.Year}-0006 is waiting for payment", "money", "/invoices", TimeSpan.FromHours(20), true); }
        Note(dispatcher.Id, "3 bookings need a pickup slot", "alert", "/dispatch/bookings", TimeSpan.FromMinutes(12)); Note(dispatcher.Id, "Truck HH-MK 7781 reported a delay on the A7", "alert", "/dispatch/fleet", TimeSpan.FromHours(1));
    }
}
