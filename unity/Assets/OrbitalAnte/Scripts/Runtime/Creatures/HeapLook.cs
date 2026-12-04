using System;
using OrbitalAnte.Planets;

namespace OrbitalAnte.Creatures
{
    /// <summary>How the Ambusher's heap is drawn, which decides which paint its tint is worked out from.</summary>
    public enum HeapPaint
    {
        /// <summary>A shader of someone else's (Unity's own, under simple shaders): left as it is.</summary>
        None,
        /// <summary>The game's model shader with the heap's pictures: the paint as the pictures hold it.</summary>
        Pictures,
        /// <summary>The game's own shaders with no pictures (missing, or Shine at 0): the paint as the model's corners hold it.</summary>
        Corners,
    }

    /// <summary>
    /// The heap of ground an Ambusher throws up round the mouth of its burrow, and pushes along over itself as it
    /// tunnels (the <see cref="AmbusherLayout.RimPiece"/> of its model), in the colour of the ground it is made of
    /// (Ralph loop pass 18). The model paints it one dark brown earth (the "earth" paint of
    /// <c>tools/blender/build_creatures.py</c>), so on Mars's red sand, Titan's dark sand or Earth's pale dunes it was a
    /// heap of somewhere else: a thing laid on the ground, not the ground pushed up. The game tints it (the model shader's
    /// <c>_BaseColor</c>, through a property block on its one renderer) by the colour the ground under it is drawn in
    /// over the paint's own colour: the paint as the heap's pictures hold it (<see cref="PicturesR"/>), or as its corners
    /// hold it (<see cref="CornersR"/>) where it is drawn with no pictures, both measured from the model's own files by
    /// the rule test <c>HeapLookTests</c>. Its open faces come out in the ground's own hue, a shade darker
    /// (<see cref="Fresh"/>: sand just turned over is damp under its dry crust, and the heap stays a mark the player can
    /// find), and its folds and its pit stay as much darker as the paint made them. Its paint is far darker and more
    /// varied than pale sand, so on the palest sand (Earth's dunes, the lightest of Mars's) the tint is held down, hue
    /// kept, until its brightest open faces (<see cref="PicturesTopR"/>, the 99th per cent by area) are no brighter than
    /// <see cref="MostLight"/>, the palest any coloured ground may be: there it is darker again, like wet sand. It is
    /// looked at again as the heap moves (<see cref="LookAgainAfter"/> metres), at most <see cref="LooksASecond"/> times a
    /// second, and every <see cref="RestLookAfter"/> seconds while it lies still, and never in the practice range, which
    /// has no world's ground to take the colour of. The dial <c>AmbusherRules.heapTakesGround</c> leaves the heap in its
    /// own paint, to compare.
    /// </summary>
    public static class HeapLook
    {
        /// <summary>
        /// The earth's open faces as the heap's pictures paint them, in linear colour: the mean over the heap's faces
        /// outside its pit (<see cref="PitShare"/>) where the pictures' hollow mask says open (<see cref="OpenFrom"/>),
        /// with the light those hollows take away.
        /// </summary>
        public const double PicturesR = 0.0771, PicturesG = 0.0585, PicturesB = 0.0409;
        /// <summary>The same open faces' brightest, each channel's 99th per cent by area, on the pictures.</summary>
        public const double PicturesTopR = 0.1634, PicturesTopG = 0.1221, PicturesTopB = 0.0823;
        /// <summary>The earth's open faces as the heap's corners paint them, in linear colour.</summary>
        public const double CornersR = 0.1062, CornersG = 0.0782, CornersB = 0.0512;
        /// <summary>The same open faces' brightest, each channel's 99th per cent by area, by the corners.</summary>
        public const double CornersTopR = 0.1492, CornersTopG = 0.1102, CornersTopB = 0.0719;
        /// <summary>The pictures' hollow mask (red) from which a face counts as open: folds are darker on purpose.</summary>
        public const double OpenFrom = 0.85;
        /// <summary>Corners nearer the heap's axis than its hole's radius times this are the pit, painted near black on purpose.</summary>
        public const double PitShare = 1.1;
        /// <summary>
        /// How bright the heap's open faces are against the ground's, in linear light: sand just dug is damp and a shade
        /// darker than its sunned crust (about 0.85 of the ground's brightness as the screen shows it). Pass 18's design
        /// review took it from 0.8 to 0.7: a worm's heap first comes 15 to 26 m off, a few dots high on the Deck, and at
        /// 0.8 it was hardly darker than the sand there (Titan's least of all).
        /// </summary>
        public const double Fresh = 0.7;
        /// <summary>
        /// The brightest the heap's brightest open faces may be made (each channel, linear): the palest any coloured
        /// ground may be (0.86 as the screen shows it, the rule test <c>GroundColours_AreNeverGarish_...</c>), so a heap is
        /// never paler than the sand it is made of.
        /// </summary>
        public const double MostLight = 0.71;
        /// <summary>Metres the heap moves before the ground's colour under it is looked at again.</summary>
        public const double LookAgainAfter = 0.5;
        /// <summary>The most times a second the ground's colour under the heap is looked at.</summary>
        public const double LooksASecond = 4.0;
        /// <summary>
        /// Seconds after which a heap lying still is looked at again: a worm wakes 70 to 110 m from the player, where the
        /// tile under it is coarse, and the tile built finer as they come can be a little different in colour.
        /// </summary>
        public const double RestLookAfter = 2.0;

        /// <summary>
        /// The tint that makes the heap's open faces the ground's colour (<see cref="Fresh"/> as bright), held down with
        /// its hue kept until its brightest open faces are no brighter than <see cref="MostLight"/>: the ground's colour
        /// as its mesh carries it (linear where the game draws in linear colour, as the tiles' are), with the ground
        /// shader's soil drift on average (<see cref="GroundRelief.AverageDrift"/>), over the paint the heap is drawn with.
        /// White for <see cref="HeapPaint.None"/>, and for a ground colour that is not a colour.
        /// </summary>
        public static void Tint(double groundR, double groundG, double groundB, HeapPaint paint, out float r, out float g, out float b)
        {
            r = g = b = 1f;
            if (paint == HeapPaint.None || double.IsNaN(groundR + groundG + groundB) || double.IsInfinity(groundR + groundG + groundB)) return;
            GroundRelief.AverageDrift(ref groundR, ref groundG, ref groundB);
            bool pictures = paint == HeapPaint.Pictures;
            double tr = Math.Max(0.0, Fresh * groundR / (pictures ? PicturesR : CornersR));
            double tg = Math.Max(0.0, Fresh * groundG / (pictures ? PicturesG : CornersG));
            double tb = Math.Max(0.0, Fresh * groundB / (pictures ? PicturesB : CornersB));
            double brightest = Math.Max(tr * (pictures ? PicturesTopR : CornersTopR),
                Math.Max(tg * (pictures ? PicturesTopG : CornersTopG), tb * (pictures ? PicturesTopB : CornersTopB)));
            double hold = brightest > MostLight ? MostLight / brightest : 1.0;
            r = (float)(tr * hold);
            g = (float)(tg * hold);
            b = (float)(tb * hold);
        }

        /// <summary>
        /// Whether to look at the ground's colour under the heap again: never looked at yet, or moved
        /// <see cref="LookAgainAfter"/> metres since, or lain still <see cref="RestLookAfter"/> seconds, and never within a
        /// <see cref="LooksASecond"/>'s share of a second of the last look.
        /// </summary>
        public static bool LookAgain(bool looked, double movedSince, double secondsSince)
        {
            if (!looked) return true;
            if (secondsSince < 1.0 / LooksASecond) return false;
            return movedSince >= LookAgainAfter || secondsSince >= RestLookAfter;
        }
    }
}
