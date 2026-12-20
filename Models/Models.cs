namespace HaulSync.Models;

// One class per SQL table. Property names match the column names.
public class User
{
    public Guid Id { get; set; } public string Role { get; set; } = "";
    public string FirstName { get; set; } = ""; public string LastName { get; set; } = "";
    public string? Email { get; set; } public string? Phone { get; set; } public string PasswordHash { get; set; } = "";
    public string Kind { get; set; } = ""; public string? Business { get; set; }
    public string State { get; set; } = ""; public string City { get; set; } = "Berlin"; public string? ReturnCity { get; set; }
    public bool Available { get; set; } public double? Lat { get; set; } public double? Lon { get; set; }
    public string Verify { get; set; } = "Unverified"; public int Epoch { get; set; } public bool SupportAccess { get; set; }
    public double Rating { get; set; } = 5; public int TotalTrips { get; set; } public int ExperienceYears { get; set; }
    public string? LicenseNumber { get; set; } public string Address { get; set; } = ""; public DateTime Joined { get; set; }
    public string FullName => (FirstName + " " + LastName).Trim();
}
public class Vehicle
{
    public Guid Id { get; set; } public Guid DriverId { get; set; } public string Plate { get; set; } = ""; public string Model { get; set; } = "";
    public string Kind { get; set; } = ""; public string Color { get; set; } = "#e5e7eb";
    public int CapacityKg { get; set; } public int CapacityPallets { get; set; } public int VolumeM3 { get; set; }
    public int OdometerKm { get; set; } public int OilDueKm { get; set; } public int TiresDueKm { get; set; } public int FuelPercent { get; set; }
    public string Status { get; set; } = "Idle"; public DateTime Updated { get; set; }
}
public class Load
{
    public string Id { get; set; } = ""; public Guid VendorId { get; set; } public string Vendor { get; set; } = "";
    public string Origin { get; set; } = ""; public string Dest { get; set; } = ""; public string Cargo { get; set; } = ""; public int Kg { get; set; }
    public string Status { get; set; } = "Open"; public string PickupAddress { get; set; } = ""; public string DeliveryAddress { get; set; } = "";
    public int Pallets { get; set; } public double VolumeM3 { get; set; } public bool Fragile { get; set; } public bool Urgent { get; set; }
    public string? Notes { get; set; } public DateTime Created { get; set; }
}
public class Agreement
{
    public Guid Id { get; set; } public string LoadId { get; set; } = ""; public Guid DriverId { get; set; } public Guid VendorId { get; set; }
    public decimal Price { get; set; } public bool ReturnRate { get; set; } public string SignedBy { get; set; } = "";
    public string Step { get; set; } = "Accepted"; public double Progress { get; set; } public DateTime Created { get; set; }
    public DateTime? Slot { get; set; } public bool SlotConfirmed { get; set; } public DateTime Eta { get; set; } public int DelayMinutes { get; set; }
    public string? PodPhoto { get; set; } public string? PodSignedBy { get; set; }
}
public class TrackEvent { public Guid Id { get; set; } public Guid AgreementId { get; set; } public string Title { get; set; } = ""; public string City { get; set; } = ""; public double Lat { get; set; } public double Lon { get; set; } public DateTime Time { get; set; } }
public class Message { public Guid Id { get; set; } public Guid AgreementId { get; set; } public Guid SenderId { get; set; } public string Text { get; set; } = ""; public DateTime Sent { get; set; } }
public class Notification { public Guid Id { get; set; } public Guid UserId { get; set; } public string Text { get; set; } = ""; public string Kind { get; set; } = "info"; public string? Link { get; set; } public bool Read { get; set; } public DateTime Created { get; set; } }
public class Invoice { public Guid Id { get; set; } public string Number { get; set; } = ""; public Guid AgreementId { get; set; } public Guid VendorId { get; set; } public Guid DriverId { get; set; } public decimal Net { get; set; } public decimal Vat { get; set; } public decimal Total { get; set; } public string Status { get; set; } = "Sent"; public DateTime Issued { get; set; } public DateTime Due { get; set; } public DateTime? PaidOn { get; set; } }
public class Review { public Guid Id { get; set; } public Guid AgreementId { get; set; } public Guid FromUserId { get; set; } public Guid ToUserId { get; set; } public int Stars { get; set; } public string Comment { get; set; } = ""; public DateTime Created { get; set; } }
public class UserDoc { public Guid Id { get; set; } public Guid UserId { get; set; } public string Type { get; set; } = ""; public string FileName { get; set; } = ""; public string Status { get; set; } = "Pending"; public DateTime Uploaded { get; set; } }
public class Mail { public Guid Id { get; set; } public Guid AgreementId { get; set; } public string ToAddress { get; set; } = ""; public string Subject { get; set; } = ""; public string Html { get; set; } = ""; public DateTime Sent { get; set; } }
public class Bid { public Guid Id { get; set; } public string LoadId { get; set; } = ""; public Guid DriverId { get; set; } public decimal Amount { get; set; } public string Note { get; set; } = ""; public string Status { get; set; } = "Pending"; public DateTime Created { get; set; } }
public record City(string Name, string State, double Lat, double Lon, string Zip);
public record TruckMatch(User Driver, double Miles, bool Returning, int Market, int Offer, int Score = 0, string Reason = "");
