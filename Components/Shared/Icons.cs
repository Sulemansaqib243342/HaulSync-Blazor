namespace HaulSync.Components.Shared;

/// <summary>SVG path data for every icon (copied from the ICONS object of the HTML file).</summary>
public static class Icons
{
    public static readonly Dictionary<string, string> Paths = new()
    {
        ["grid"] = "<rect x='3' y='3' width='7' height='7' rx='2'/><rect x='14' y='3' width='7' height='7' rx='2'/><rect x='3' y='14' width='7' height='7' rx='2'/><rect x='14' y='14' width='7' height='7' rx='2'/>",
        ["box"] = "<path d='M21 8l-9-5-9 5v8l9 5 9-5z'/><path d='M3 8l9 5 9-5M12 13v8'/>",
        ["truck"] = "<path d='M2 6h11v10H2zM13 9h5l3 3v4h-8'/><circle cx='7' cy='17.5' r='2'/><circle cx='17' cy='17.5' r='2'/>",
        ["pin"] = "<path d='M12 21s7-6.2 7-11a7 7 0 10-14 0c0 4.8 7 11 7 11z'/><circle cx='12' cy='10' r='2.5'/>",
        ["mail"] = "<rect x='3' y='5' width='18' height='14' rx='3'/><path d='M3 7l9 6 9-6'/>",
        ["plus"] = "<path d='M12 5v14M5 12h14'/>",
        ["list"] = "<path d='M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01'/>",
        ["bell"] = "<path d='M18 8a6 6 0 10-12 0c0 7-3 8-3 8h18s-3-1-3-8M10 21h4'/>",
        ["out"] = "<path d='M9 21H5a2 2 0 01-2-2V5a2 2 0 012-2h4M16 17l5-5-5-5M21 12H9'/>",
        ["euro"] = "<path d='M17 6a7 7 0 100 12M4 10h9M4 14h9'/>",
        ["check"] = "<path d='M20 6L9 17l-5-5'/>",
        ["users"] = "<circle cx='9' cy='8' r='3.5'/><path d='M2.5 20c0-3.5 3-6 6.5-6s6.5 2.5 6.5 6'/>",
        ["doc"] = "<path d='M14 3H7a2 2 0 00-2 2v14a2 2 0 002 2h10a2 2 0 002-2V8z'/><path d='M14 3v5h5M9 13h6M9 17h6'/>",
        ["map"] = "<path d='M9 4L3 6.5v13L9 17l6 3 6-2.5v-13L15 7z'/><path d='M9 4v13M15 7v13'/>",
        ["chat"] = "<path d='M21 12a8 8 0 01-11.5 7.2L4 20l1-4.2A8 8 0 1121 12z'/>",
        ["phone"] = "<path d='M5 4h4l2 5-2.5 1.5a11 11 0 005 5L15 13l5 2v4a2 2 0 01-2 2A16 16 0 013 6a2 2 0 012-2z'/>",
        ["star"] = "<path d='M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1L3.2 9.5l6.1-.9z'/>",
        ["print"] = "<path d='M7 9V3h10v6M7 17H5a2 2 0 01-2-2v-4a2 2 0 012-2h14a2 2 0 012 2v4a2 2 0 01-2 2h-2'/><rect x='7' y='14' width='10' height='7'/>",
        ["clock"] = "<circle cx='12' cy='12' r='9'/><path d='M12 7v5l3 2'/>",
        ["user"] = "<circle cx='12' cy='8' r='4'/><path d='M4 21c0-4 4-6 8-6s8 2 8 6'/>",
        ["lock"] = "<rect x='4' y='10' width='16' height='11' rx='3'/><path d='M8 10V7a4 4 0 018 0v3'/>",
        ["copy"] = "<rect x='9' y='9' width='11' height='11' rx='3'/><path d='M5 15V6a2 2 0 012-2h9'/>",
        ["back"] = "<path d='M19 12H5M11 6l-6 6 6 6'/>",
        ["shield"] = "<path d='M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z'/><path d='M8.5 12l2.5 2.5 4.5-5'/>",
        ["sun"] = "<circle cx='12' cy='12' r='4'/><path d='M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4'/>",
        ["moon"] = "<path d='M21 12.8A9 9 0 1111.2 3a7 7 0 009.8 9.8z'/>",
        ["auto"] = "<circle cx='12' cy='12' r='9'/><path d='M12 3a9 9 0 010 18z' fill='currentColor'/>",
        ["more"] = "<circle cx='5' cy='12' r='1.6'/><circle cx='12' cy='12' r='1.6'/><circle cx='19' cy='12' r='1.6'/>",
        ["share"] = "<circle cx='18' cy='5' r='3'/><circle cx='6' cy='12' r='3'/><circle cx='18' cy='19' r='3'/><path d='M8.6 13.5l6.8 4M15.4 6.5l-6.8 4'/>",
        ["nav"] = "<path d='M3 11l18-8-8 18-2-8z'/>",
        ["download"] = "<path d='M12 3v12M7 10l5 5 5-5M4 21h16'/>",
        ["cal"] = "<rect x='3' y='5' width='18' height='16' rx='3'/><path d='M8 3v4M16 3v4M3 10h18'/>",
    };
}