using UnityEngine;

namespace SeatSeven
{
    /// <summary>The game's colours in one place.</summary>
    public static class Palette
    {
        public static readonly Color Wood = Make.Hex("8B5A3C");
        public static readonly Color WoodDark = Make.Hex("5E3B28");
        public static readonly Color Velvet = Make.Hex("2F7A78");
        public static readonly Color VelvetDark = Make.Hex("245F5E");
        public static readonly Color Floor = Make.Hex("C69C72");
        public static readonly Color Carpet = Make.Hex("94404A");
        public static readonly Color Wall = Make.Hex("F2E6CC");
        public static readonly Color WallLow = Make.Hex("B98457");
        public static readonly Color Body = Make.Hex("2F5F50");
        public static readonly Color BodyStripe = Make.Hex("EADBAE");
        public static readonly Color Roof = Make.Hex("3B4A52");
        public static readonly Color Metal = Make.Hex("AEB7BD");
        public static readonly Color MetalDark = Make.Hex("5D666C");
        public static readonly Color Glass = new Color(0.75f, 0.9f, 1f, 0.16f);

        public static readonly Color Sky = Make.Hex("A6D3EC");
        public static readonly Color SkyEvening = Make.Hex("F3C6A0");
        public static readonly Color Grass = Make.Hex("8CC069");
        public static readonly Color GrassDark = Make.Hex("78AE58");
        public static readonly Color Tree = Make.Hex("4E9150");
        public static readonly Color TreeLight = Make.Hex("6DB35A");
        public static readonly Color Trunk = Make.Hex("7A5235");
        public static readonly Color Hill = Make.Hex("A9D08B");
        public static readonly Color Tunnel = Make.Hex("1B1A22");

        public static readonly Color Gold = Make.Hex("FFC83D");
        public static readonly Color GoldBright = new Color(1.6f, 1.25f, 0.45f);
        public static readonly Color PlateCream = Make.Hex("F6EED8");
        public static readonly Color Digit = Make.Hex("3A2A22");
        public static readonly Color SevenDigit = Make.Hex("B3261E");

        public static readonly Color Luggage = Make.Hex("E07A3F");
        public static readonly Color Lamp = Make.Hex("F2C14E");
        public static readonly Color Dark = Make.Hex("7B68E0");
        public static readonly Color Cold = Make.Hex("4FB3E8");
        public static readonly Color Pair = Make.Hex("FF6F91");
        public static readonly Color TicketBlue = Make.Hex("5B8DEF");
        public static readonly Color Sick = Make.Hex("7BC96F");
        public static readonly Color Rival = Make.Hex("FF8A3D");
        public static readonly Color Wish = Make.Hex("FFC83D");
        public static readonly Color Good = Make.Hex("63D68F");
        public static readonly Color Bad = Make.Hex("F0564A");

        public static readonly Color Ink = Make.Hex("2B2230");
        public static readonly Color Paper = Make.Hex("FFF8EC");
        public static readonly Color PaperDim = Make.Hex("E9DDC8");
        public static readonly Color Panel = new Color(0.17f, 0.13f, 0.19f, 0.88f);
        public static readonly Color PanelLight = new Color(1f, 0.97f, 0.92f, 0.96f);
        public static readonly Color Button = Make.Hex("3F3349");
        public static readonly Color ButtonHot = Make.Hex("E8573F");

        public static Color For(Hazard hazard)
        {
            switch (hazard)
            {
                case Hazard.Tunnel: return Dark;
                case Hazard.Wind: return Cold;
                case Hazard.Brake: return Luggage;
                case Hazard.Ticket: return TicketBlue;
                default: return Lamp;
            }
        }

        public static Icon IconFor(Hazard hazard)
        {
            switch (hazard)
            {
                case Hazard.Tunnel: return Icon.Moon;
                case Hazard.Wind: return Icon.Snow;
                case Hazard.Brake: return Icon.Suitcase;
                case Hazard.Ticket: return Icon.Ticket;
                default: return Icon.Lamp;
            }
        }

        public static string KeyFor(Hazard hazard) => "hazard." + hazard.ToString().ToLowerInvariant();
    }
}
