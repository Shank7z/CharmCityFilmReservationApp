using UnityEngine;

// Shared colors for the CCF interface and runtime-generated content.
public static class CcfUiStyle
{
    public const float CardSpacing = 16f;
    public static readonly Color Background = new Color32(20, 19, 33, 255);
    public static readonly Color Surface = new Color32(33, 30, 49, 255);
    public static readonly Color Raised = new Color32(48, 42, 68, 255);
    public static readonly Color Border = new Color32(69, 61, 91, 255);
    public static readonly Color Text = new Color32(245, 242, 255, 255);
    public static readonly Color Muted = new Color32(183, 176, 205, 255);
    public static readonly Color Accent = new Color32(181, 153, 255, 255);
    public static readonly Color Primary = new Color32(104, 65, 190, 255);
    public static readonly Color Approved = new Color32(111, 220, 181, 255);
    public static readonly Color Requested = new Color32(255, 203, 112, 255);
    public static readonly Color Denied = new Color32(255, 147, 158, 255);
    public static readonly Color DialogOutline = new Color32(151, 140, 178, 255);
    public static readonly Color DialogScrim = new Color(0.04f, 0.03f, 0.08f, 0.72f);

    public const int RoomCount = 5;
    private static readonly string[] RoomNames = { "Sound Stage", "Conference", "Work Room", "Editing Bay", "KRASH" };
    public static string RoomName(int id) => id >= 1 && id <= RoomNames.Length ? RoomNames[id - 1] : "Room";
    private static readonly Color[] Rooms =
    {
        new Color32(132, 165, 218, 255), // Blue
        new Color32(105, 179, 162, 255), // Teal
        new Color32(212, 143, 129, 255), // Terracotta
        new Color32(172, 146, 207, 255), // Violet
        new Color32(190, 160, 113, 255)  // Sand
    };

    private static readonly Color[] MonthRooms =
    {
        new Color32(91, 166, 232, 255), new Color32(76, 183, 155, 255),
        new Color32(228, 139, 108, 255), new Color32(199, 129, 226, 255),
        new Color32(207, 169, 93, 255)
    };

    public static Color Room(int id) => id >= 1 && id <= Rooms.Length ? Rooms[id - 1] : Muted;

    // A dark room tint keeps the matching room-colored label readable.
    public static Color RoomSurface(int id) => Color.Lerp(Surface, Room(id), .18f);
    public static Color MonthRoom(int id) => id >= 1 && id <= MonthRooms.Length ? MonthRooms[id - 1] : Muted;
    public static Color MonthRoomSurface(int id) => Color.Lerp(Surface, MonthRoom(id), .34f);

    public static string RoomLegendMarkup(bool monthView = false)
    {
        string[] names = { "SND Sound Stage", "CONF Conference", "WORK Work Room", "EDIT Editing Bay", "KRASH" };
        for (int i = 0; i < names.Length; i++)
            names[i] = $"<color=#{ColorUtility.ToHtmlStringRGB(monthView ? MonthRoom(i + 1) : Room(i + 1))}>{names[i]}</color>";
        return string.Join($"<color=#{ColorUtility.ToHtmlStringRGB(Muted)}> · </color>", names);
    }

    public static Color Status(string status)
    {
        switch (status?.Trim().ToLowerInvariant())
        {
            case "approved": return Approved;
            case "requested": return Requested;
            case "denied": return Denied;
            default: return Muted;
        }
    }
}
