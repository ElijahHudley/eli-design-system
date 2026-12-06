namespace StudioEli;

// Measures and timings the handoff defines that tools/gen_tokens.py does not emit from tokens.json.
// Each value names the handoff line it comes from. Move them into tokens.json when the generator learns them.
public static partial class Tokens
{
    /// <summary>Component measures, theme independent.</summary>
    public static class Measure
    {
        /// <summary>STUDIO ELI phone top bar (shared/02 Scales: header 52 STUDIO ELI phone).</summary>
        public const double HeaderSe = 52;
        /// <summary>Desktop top bar (shared/02 Scales: 48 desktop top bar; SOURCE 06 desktop admin).</summary>
        public const double TopBar = 48;
        /// <summary>Extremo custom title strip (extremo 04 §2.6: 32 tall).</summary>
        public const double TitleStrip = 32;
        /// <summary>STUDIO ELI mode bar (shared/02 Scales: tab bar 52 / 56; SOURCE 06 mobile mode bar 56).</summary>
        public const double ModeBar = 56;
        /// <summary>STUDIO ELI desktop rail (shared/02 Scales: sidebar 240–260; SOURCE 06 rail 240–260).</summary>
        public const double SidebarSe = 240;
        /// <summary>Desktop table row (shared/02 Density: desktop tables row 36; extremo 02 C-06).</summary>
        public const double TableRow = 36;
        /// <summary>Desktop filmstrip (SOURCE 06 grids: filmstrip 112).</summary>
        public const double Filmstrip = 112;
        /// <summary>Desktop left panel (SOURCE 06 grids: left panel 272).</summary>
        public const double PanelLeft = 272;
        /// <summary>Desktop right panel (SOURCE 06 grids: right panel 336).</summary>
        public const double PanelRight = 336;
        /// <summary>Construction grid cell (shared/02 motif tokens: construction grid 39).</summary>
        public const double ConstructionCell = 39;
        /// <summary>Perspective grid cell (extremo 03 §3: 44 cell lines).</summary>
        public const double PerspectiveCell = 44;
        /// <summary>Scanline pitch: 2 on, 2 off (extremo 01 §6 M-07).</summary>
        public const double ScanlinePitch = 2;
        /// <summary>Square chart marker (shared/08 Lines: markers are 5 px squares).</summary>
        public const double ChartMarker = 5;
        /// <summary>Repeat-one badge on a transport button (extremo 02 C-02: badge 13 square).</summary>
        public const double TransportBadge = 13;
        /// <summary>Dancing EQ bar (extremo 02 C-11: 3 bars × 2 wide, 12 tall).</summary>
        public const double EqBar = 2;
        /// <summary>EQ band column height (extremo 02 C-11: 150 tall column).</summary>
        public const double EqBand = 150;
    }

    /// <summary>Ambient and functional loop durations in ms (SOURCE 08 dur-ambient and primitives; extremo 03 §3).</summary>
    public static class Loop
    {
        /// <summary>Skeleton shimmer, 1.2 s linear.</summary>
        public const int Shimmer = 1200;
        /// <summary>Indeterminate bar, 1.1 s ease-sweep; 34 percent of the track travels.</summary>
        public const int Indeterminate = 1100;
        /// <summary>Countdown bar, 8 s linear, fires retry.</summary>
        public const int Countdown = 8000;
        /// <summary>Category marquee, 18 s.</summary>
        public const int Marquee = 18000;
        /// <summary>Route and load bar, 900 ms ease-out.</summary>
        public const int RouteBar = 900;
        /// <summary>Status pulse, 1.6 s.</summary>
        public const int Pulse = 1600;
        /// <summary>LINK beacon blink: 500 ms on in a 1.3 s cycle.</summary>
        public const int BeaconOn = 500;
        /// <summary>LINK beacon cycle.</summary>
        public const int BeaconCycle = 1300;
        /// <summary>Dancing EQ bar periods: 0.9, 0.8, 1.1 s.</summary>
        public static readonly int[] Eq = [900, 800, 1100];
        /// <summary>Now Playing art scales 0.9 to 1 over 600 ms (extremo 03 §3).</summary>
        public const int NowPlayingArt = 600;
    }

    /// <summary>Chart rules (shared/08 Visual language).</summary>
    public static class Chart
    {
        /// <summary>Area fill alpha: the accent-dim alpha, 10–14 percent.</summary>
        public const float AreaAlpha = .12f;
        /// <summary>Bar gap inside a group: the seam.</summary>
        public const double BarGap = 2;
        /// <summary>Markers show when a series has this many points or fewer.</summary>
        public const int MarkerMaxPoints = 12;
    }
}
