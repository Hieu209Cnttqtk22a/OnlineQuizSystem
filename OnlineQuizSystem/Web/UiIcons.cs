using Microsoft.AspNetCore.Html;

namespace OnlineQuizSystem.Web;

public static class UiIcons
{
    private static readonly Dictionary<string, string> Paths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["logo"] = "M3 5.5C7 4 9 4.5 12 7v13c-3-2.5-5-3-9-1.5z M21 5.5C17 4 15 4.5 12 7v13c3-2.5 5-3 9-1.5z",
        ["grid"] = "M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z",
        ["chart"] = "M4 4v16h16 M8 16v-4 M13 16V8 M18 16V5",
        ["list"] = "M8 5h12 M8 12h12 M8 19h12 M4 5h.01 M4 12h.01 M4 19h.01",
        ["history"] = "M3 12a9 9 0 1 1 2.6 6.4 M3 5v7h7 M12 8v4l3 2",
        ["file"] = "M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z M14 3v6h6 M8 13h8 M8 17h5",
        ["check"] = "m5 12 4 4L19 6",
        ["verified"] = "M8 3h8l5 5v8l-5 5H8l-5-5V8z m0 9 3 3 5-6",
        ["pen"] = "m13 6 5 5 M4 20l1-5L16 4a2 2 0 0 1 3 0l1 1a2 2 0 0 1 0 3L9 19z",
        ["people"] = "M17 21v-2a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v2 M7 7a3 3 0 1 0 6 0 3 3 0 1 0-6 0 M16 4a3 3 0 0 1 0 6 M21 21v-2a4 4 0 0 0-3-4",
        ["plus"] = "M12 5v14 M5 12h14",
        ["search"] = "M4 10.5a6.5 6.5 0 1 0 13 0 6.5 6.5 0 1 0-13 0 M16 16l4 4",
        ["arrow"] = "M4 12h15 m-6-6 6 6-6 6",
        ["back"] = "M20 12H5 m6-6-6 6 6 6",
        ["chevron"] = "m9 6 6 6-6 6",
        ["down"] = "m6 9 6 6 6-6",
        ["exit"] = "M10 4H5v16h5 m4-12 4 4-4 4 M8 12h10",
        ["flask"] = "M9 3h6 M10 3v7l-6 9a1 1 0 0 0 1 2h14a1 1 0 0 0 1-2l-6-9V3 M8 15h8",
        ["lock"] = "M6 10h12a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z M8 10V7a4 4 0 0 1 8 0v3",
        ["info"] = "M3 12a9 9 0 1 0 18 0 9 9 0 1 0-18 0 M12 11v5 M12 8h.01"
    };

    public static IHtmlContent Render(string name, int size = 20)
    {
        if (!Paths.TryGetValue(name, out var d))
        {
            d = Paths["info"];
        }

        var safeSize = Math.Clamp(size, 12, 64);
        var svg =
            $"<svg aria-hidden=\"true\" width=\"{safeSize}\" height=\"{safeSize}\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\" class=\"qr-icon\">" +
            $"<path d=\"{d}\" /></svg>";

        return new HtmlString(svg);
    }
}
