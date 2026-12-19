using System.Globalization;
using HaulSync.Models;

namespace HaulSync.Services;

/// <summary>Cities, distances, prices and formatting helpers (port of the "GEO + METRICS" section).</summary>
public static class Geo
{
    public const int Radius = 150; // miles
    public static readonly City[] Cities =
    [
        new("Berlin","Berlin",52.52,13.40,"10115"), new("Hamburg","Hamburg",53.55,9.99,"20095"), new("München","Bayern",48.14,11.58,"80331"),
        new("Köln","Nordrhein-Westfalen",50.94,6.96,"50667"), new("Frankfurt","Hessen",50.11,8.68,"60311"), new("Stuttgart","Baden-Württemberg",48.78,9.18,"70173"),
        new("Düsseldorf","Nordrhein-Westfalen",51.23,6.78,"40213"), new("Dortmund","Nordrhein-Westfalen",51.51,7.47,"44135"), new("Leipzig","Sachsen",51.34,12.37,"04109"),
        new("Dresden","Sachsen",51.05,13.74,"01067"), new("Hannover","Niedersachsen",52.37,9.73,"30159"), new("Nürnberg","Bayern",49.45,11.08,"90402"),
        new("Bremen","Bremen",53.08,8.80,"28195"), new("Kassel","Hessen",51.31,9.48,"34117"), new("Magdeburg","Sachsen-Anhalt",52.13,11.63,"39104"), new("Würzburg","Bayern",49.79,9.95,"97070"),
    ];
    public static readonly string[] States = ["Baden-Württemberg","Bayern","Berlin","Brandenburg","Bremen","Hamburg","Hessen","Mecklenburg-Vorpommern","Niedersachsen","Nordrhein-Westfalen","Rheinland-Pfalz","Saarland","Sachsen","Sachsen-Anhalt","Schleswig-Holstein","Thüringen"];
    public static readonly string[] Steps = ["Accepted", "PickedUp", "InTransit", "Arrived", "Unloading", "Delivered"];
    public static readonly string[] TruckKinds = ["Box truck", "Flatbed", "Reefer 40t", "Curtainsider", "Tanker"];
    public static readonly string[] ShipKinds = ["Pallets", "Machinery", "Food (chilled)", "Auto parts", "Bulk / steel"];
    public static readonly string[] CargoKinds = ["Pallets", "Machinery", "Food (chilled)", "Auto parts", "Bulk / steel", "Retail goods", "Beverages", "Electronics"];

    public static City C(string name) => Cities.First(c => c.Name == name);
    static double Rad(double x) => x * Math.PI / 180;
    public static double MilesLL(double a1, double o1, double a2, double o2)
    {
        double dA = Rad(a2 - a1), dO = Rad(o2 - o1);
        double a = Math.Pow(Math.Sin(dA / 2), 2) + Math.Cos(Rad(a1)) * Math.Cos(Rad(a2)) * Math.Pow(Math.Sin(dO / 2), 2);
        return 2 * 3958.8 * Math.Asin(Math.Sqrt(a));
    }
    public static double Miles(string a, string b) { var x = C(a); var y = C(b); return MilesLL(x.Lat, x.Lon, y.Lat, y.Lon); }
    public static int MarketPrice(string o, string d) => (int)(Math.Round(Miles(o, d) * 2.1 / 10, MidpointRounding.AwayFromZero) * 10);
    public static int ReturnPrice(int market) => (int)(Math.Round(market * .8 / 10, MidpointRounding.AwayFromZero) * 10);

    static readonly CultureInfo De = new("de-DE"), En = new("en-GB");
    public static string Eur(double n) => "€" + Math.Round(n).ToString("N0", De);
    public static string Eur(decimal n) => Eur((double)n);
    public static string Eur(int n) => Eur((double)n);
    public static string Num(double n) => n.ToString("N0", De);
    public static string D1(DateTime t) => t.ToLocalTime().ToString("d MMM yyyy", En);
    public static string Tm(DateTime t) => t.ToLocalTime().ToString("HH:mm", De);
    public static string DT(DateTime t) => t.ToLocalTime().ToString("ddd d MMM, HH:mm", En);
    public static string Ago(DateTime t)
    {
        var m = (DateTime.UtcNow - t).TotalMinutes;
        return m < 1 ? "just now" : m < 60 ? (int)m + " min ago" : m < 1440 ? (int)(m / 60) + " h ago" : (int)(m / 1440) + " d ago";
    }
    public static string Initials(string n) => string.Concat(n.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(x => x[0]));
    public static int StepIdx(string s) => Array.IndexOf(Steps, s);
    public static string StepLabel(string s) => s switch { "PickedUp" => "Picked up", "InTransit" => "In transit", _ => s };
    public static double Overall(Agreement a) => a.Step switch { "Accepted" => 0, "PickedUp" => .1, "InTransit" => .1 + .8 * a.Progress, "Arrived" => .92, "Unloading" => .96, _ => 1 };
    public static string StatusOf(Load l, Agreement? a) => a == null ? l.Status : a.Step == "Delivered" ? "Delivered" : a.Step == "Accepted" ? "Booked" : "In transit";
    public static string Css(string s) => s.Replace(" ", "");
    public static string? PhoneNorm(string? raw)
    {
        var d = new string((raw ?? "").Where(char.IsDigit).ToArray());
        if (d.StartsWith("0049")) d = d[4..]; else if (d.StartsWith("49")) d = d[2..]; else if (d.StartsWith('0')) d = d[1..];
        return d.Length < 10 || d.Length > 11 || !System.Text.RegularExpressions.Regex.IsMatch(d, "^1[567]") ? null : "+49" + d;
    }
    // x/y position of a city on the little SVG map
    public static (double X, double Y) Pt(City c) => ((c.Lon - 5.5) * 38 + 14, (55.2 - c.Lat) * 52 + 14);
}
