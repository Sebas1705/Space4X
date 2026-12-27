using System.Collections.Generic;
using Godot;

namespace Space4X.Game;

/// <summary>Line drawings made for this game. They are kept as text and drawn sharp at any size.</summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["power"] = "<path d='M13 2 5 13h6l-1 9 9-12h-6z' fill='#ffd76a' stroke='#ffd76a'/>",
        ["ore"] = "<path d='M12 2 21 9 17 21H7L3 9z' fill='#ff9b6b' fill-opacity='.35' stroke='#ff9b6b'/><path d='M3 9h18M12 2 9 9l3 12 3-12z' stroke='#ff9b6b'/>",
        ["food"] = "<path d='M12 22V9' stroke='#7fe08a'/><path d='M12 12C12 6 7 4 4 4c0 5 3 8 8 8zM12 9c0-4 4-7 8-7 0 5-3 8-8 8z' fill='#7fe08a' fill-opacity='.45' stroke='#7fe08a'/>",
        ["insight"] = "<circle cx='12' cy='12' r='2.6' fill='#8fc7ff' stroke='#8fc7ff'/><ellipse cx='12' cy='12' rx='10' ry='4' stroke='#8fc7ff'/><ellipse cx='12' cy='12' rx='10' ry='4' transform='rotate(60 12 12)' stroke='#8fc7ff'/><ellipse cx='12' cy='12' rx='10' ry='4' transform='rotate(120 12 12)' stroke='#8fc7ff'/>",
        ["System"] = "<circle cx='12' cy='12' r='3.4' fill='#dfe9ff'/><ellipse cx='12' cy='12' rx='10' ry='4.6' transform='rotate(-24 12 12)'/><circle cx='20' cy='7.4' r='1.8' fill='#dfe9ff'/>",
        ["Colonies"] = "<path d='M4 21V10l5-4v15M9 21V3l6 4v14M15 21v-9l5 2v7M2 21h20'/><path d='M12 9v1M12 13v1M6.500 12v1M17.500 16v1'/>",
        ["Fleets"] = "<path d='M12 2c2 3 3 7 3 11l5 5-5-1-3 4-3-4-5 1 5-5c0-4 1-8 3-11z' fill='#dfe9ff' fill-opacity='.25'/>",
        ["Research"] = "<path d='M9 2h6M10 2v7L4 19a2 2 0 0 0 2 3h12a2 2 0 0 0 2-3L14 9V2'/><path d='M7 15h10l2.500 5H4.500z' fill='#dfe9ff' fill-opacity='.4' stroke='none'/>",
        ["Empires"] = "<path d='M4 22V3c5-3 9 3 16 0v11c-7 3-11-3-16 0' fill='#dfe9ff' fill-opacity='.25'/>",
        ["Advisors"] = "<circle cx='12' cy='8' r='4.500'/><path d='M3.500 22c0-5 4-7.500 8.500-7.500s8.500 2.500 8.500 7.500'/>",
        ["News"] = "<path d='M12 13v9M8 22h8'/><circle cx='12' cy='10' r='2' fill='#dfe9ff'/><path d='M7.500 14.500a6.400 6.400 0 0 1 0-9M16.500 5.500a6.400 6.400 0 0 1 0 9M4.500 17.500a10.600 10.600 0 0 1 0-15M19.500 2.500a10.600 10.600 0 0 1 0 15'/>",
        ["Help"] = "<circle cx='12' cy='12' r='10'/><path d='M9 9.500a3 3 0 1 1 4 2.800c-.700.300-1 .800-1 1.700v.500M12 17.500v.500'/>",
        ["pause"] = "<path d='M8 5v14M16 5v14' stroke-width='3.500'/>", ["close"] = "<path d='M6 6l12 12M18 6 6 18'/>", ["menu"] = "<path d='M4 6h16M4 12h16M4 18h16'/>",
        ["speed1"] = "<path d='M8 5l9 7-9 7z' fill='#dfe9ff'/>", ["speed2"] = "<path d='M4 5l8 7-8 7zM12 5l8 7-8 7z' fill='#dfe9ff'/>",
        ["speed3"] = "<path d='M2 6l6 6-6 6zM9 6l6 6-6 6zM16 6l6 6-6 6z' fill='#dfe9ff'/>", ["speed4"] = "<path d='M2 6l6 6-6 6zM9 6l6 6-6 6zM16 6v12M20 6v12' fill='#dfe9ff'/>",
        ["find"] = "<path d='M12 2l3 7 7 3-7 3-3 7-3-7-7-3 7-3z' fill='#ffd27a' fill-opacity='.35' stroke='#ffd27a'/><circle cx='12' cy='12' r='1.8' fill='#fff'/>",
        ["pact"] = "<circle cx='8.500' cy='12' r='6' stroke='#ffd27a'/><circle cx='15.500' cy='12' r='6'/><path d='M12 7.200a6 6 0 0 1 0 9.600 6 6 0 0 1 0-9.600z' fill='#ffd27a' fill-opacity='.5' stroke='none'/>",
        ["deal"] = "<path d='M12 3v18M7 21h10M4 7l16-2' stroke='#ffd27a'/><path d='M1.500 14 4 7l2.500 7c-1 2-4 2-5 0zM17.500 12 20 5l2.500 7c-1 2-4 2-5 0z' fill='#ffd27a' fill-opacity='.35'/>",
        ["moot"] = "<path d='M2.500 14c1 5 5 7.500 9.500 7.500s8.500-2.500 9.500-7.500z' fill='#ffd27a' fill-opacity='.35' stroke='#ffd27a'/><path d='M5 14c0-7 2-10 4-11M19 14c0-7-2-10-4-11M12 14V8'/><circle cx='12' cy='6' r='1.600' fill='#ffd27a' stroke='#ffd27a'/>",
        ["region"] = "<path d='M4 20h16M6 20v-7M10 20v-7M14 20v-7M18 20v-7M4 13h16l-8-4z'/><path d='M12 9V3l5 1.800-5 1.800' stroke='#ffd27a' fill='#ffd27a' fill-opacity='.6'/>",
        ["swarm"] = "<path d='M12 8c-2-5-7-6-10-5 0 5 3 9 8 9-3 1-5 4-4 8 3 0 5-3 6-6 1 3 3 6 6 6 1-4-1-7-4-8 5 0 8-4 8-9-3-1-8 0-10 5z' fill='#c9b6ff' fill-opacity='.35' stroke='#c9b6ff'/><circle cx='6.500' cy='7' r='1.300' fill='#ffb45e' stroke='none'/><circle cx='17.500' cy='7' r='1.300' fill='#ffb45e' stroke='none'/><path d='M12 7v9'/>",
        ["folk"] = "<path d='M3 13c0-6 4-9 9-9s9 3 9 9z' fill='#8fe6c4' fill-opacity='.3' stroke='#8fe6c4'/><path d='M2 13h20M7 13v3M12 13v7M17 13v3' stroke='#8fe6c4'/><circle cx='8.500' cy='9.500' r='1' fill='#ffd27a' stroke='none'/><circle cx='12' cy='8' r='1' fill='#ffd27a' stroke='none'/><circle cx='15.500' cy='9.500' r='1' fill='#ffd27a' stroke='none'/>",
        ["raid"] = "<path d='M12 2c-5 0-8 3-8 7 0 3 1 5 3 6l1 4h8l1-4c2-1 3-3 3-6 0-4-3-7-8-7z' fill='#ff9468' fill-opacity='.3' stroke='#ff9468'/><path d='M7 9l3 1.500M17 9l-3 1.500M12 13v2M10 19v3M14 19v3' stroke='#ff9468'/>",
        ["guardian"] = "<path d='M2 12c3-5 6-7 10-7s7 2 10 7c-3 5-6 7-10 7s-7-2-10-7z' fill='#d9c2ff' fill-opacity='.25' stroke='#d9c2ff'/><circle cx='12' cy='12' r='3.500' fill='#d9c2ff' stroke='#d9c2ff'/><path d='M12 2v1M5 4l1 1M19 4l-1 1' stroke='#d9c2ff'/>",
        ["star"] = "<circle cx='12' cy='12' r='4.500' fill='#dfe9ff' fill-opacity='.4'/><path d='M12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M19 5l-2 2M7 17l-2 2'/>",
        ["veil"] = "<circle cx='12' cy='11' r='4.500' fill='#8fa3d8' fill-opacity='.3' stroke='#8fa3d8'/><path d='M2 9c4-3 6 3 10 0s6-3 10 0M2 14c4-3 6 3 10 0s6-3 10 0M4 19c3-2 5 2 8 0s5-2 8 0' stroke='#8fa3d8'/>",
        ["beacon"] = "<path d='M9 22l1.500-12h3L15 22zM7 22h10' stroke='#ffd27a'/><path d='M12 7V2M8 7 4 4M16 7l4-3M7 10H2M17 10h5' stroke='#ffd27a'/><circle cx='12' cy='8.500' r='1.800' fill='#ffd27a' stroke='#ffd27a'/>",
        ["threshold"] = "<circle cx='12' cy='12' r='9' stroke='#ffd27a' stroke-width='2.600' stroke-dasharray='6.500 1.500'/><circle cx='12' cy='12' r='3.200' fill='#dfe9ff' fill-opacity='.8' stroke='none'/>",
        ["warn"] = "<path d='M12 3 22 20H2z' fill='#ffb347' fill-opacity='.25' stroke='#ffb347'/><path d='M12 9v5M12 17v.500' stroke='#ffb347'/>",
        ["enter"] = "<circle cx='11' cy='11' r='7'/><path d='M16 16l6 6M11 8v6M8 11h6'/>", ["galaxy"] = "<circle cx='12' cy='12' r='2' fill='#dfe9ff'/><path d='M12 8c5-1 8 3 6 7M12 16c-5 1-8-3-6-7M17 5c4 3 5 9 1 13M7 19c-4-3-5-9-1-13'/>",
        ["survey"] = "<path d='M12 21a9 9 0 0 1-9-9M12 17a5 5 0 0 1-5-5'/><path d='M12 12 20 4M16 3h5v5'/><circle cx='12' cy='12' r='1.800' fill='#dfe9ff'/>", ["claim"] = "<path d='M6 22V3M6 4l13 4-13 5' fill='#dfe9ff' fill-opacity='.35'/>",
        ["colonize"] = "<path d='M3 20a9 9 0 0 1 18 0zM12 11V3M12 4l5 2-5 2' fill='#dfe9ff' fill-opacity='.25'/>", ["people"] = "<circle cx='9' cy='8' r='3.500'/><path d='M2.500 20c0-4 3-6 6.500-6s6.500 2 6.500 6M16 5a3.500 3.500 0 0 1 0 6.500M18 14.500c2.500.700 3.700 2.700 3.700 5.500'/>",
        ["war"] = "<path d='M4 4l12 12M20 4 8 16M14 18l4-4M10 18l-4-4M17 17l3.500 3.500M7 17l-3.500 3.500'/>", ["peace"] = "<path d='M3 13c4 1 6-1 7-5 1 3 4 4 8 3 1.500-.400 2-2 1-3M10 8c-3-4-7-4-7-4 0 5 1 7 3 9M7 14c-1 3-4 4-4 4 6 3 12 1 14-7' fill='#dfe9ff' fill-opacity='.2'/>",
        ["needle"] = "<path d='M12 1l1.500 14 4 5-5.500-2-5.500 2 4-5z' fill='#dfe9ff' fill-opacity='.3'/>", ["arc"] = "<path d='M12 3v17M5 5c-3 6-1 11 7 13 8-2 10-7 7-13-1 5-3 8-7 9-4-1-6-4-7-9z' fill='#dfe9ff' fill-opacity='.3'/>", ["aegis"] = "<path d='M12 2l8 4v8l-4 3v4H8v-4l-4-3V6z' fill='#dfe9ff' fill-opacity='.3'/><path d='M12 6v9M8 8v5M16 8v5'/>",
    };
    private static readonly Dictionary<string, Texture2D> Made = [];

    public static Texture2D? Of(string? name)
    {
        if (name is null || !Shapes.TryGetValue(name, out var shape)) return null; if (Made.TryGetValue(name, out var t)) return t;
        var image = new Image(); image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='#dfe9ff' stroke-width='1.800' stroke-linecap='round' stroke-linejoin='round'>{shape}</svg>", 3); image.GenerateMipmaps();
        return Made[name] = ImageTexture.CreateFromImage(image);
    }
}
