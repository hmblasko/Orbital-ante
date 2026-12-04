using System;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// The Ambusher heard coming (Ralph loop pass 16; scorecard gap 14): while it tunnels, the sand churning over its back
    /// is one looping sound, <see cref="Event"/>, placed on it. Until this pass a worm tunnelling after the player was
    /// silent, so it could only be seen coming, by its heap, and only by someone looking that way.
    ///
    /// Its level follows how fast it moves under the ground (one held at the edge of its sand, or turning, still grinds,
    /// at <see cref="Least"/>); it eases in over <see cref="FadeIn"/> and out over <see cref="FadeOut"/>, so it never
    /// clicks on or off; it is pitched a little higher the faster it goes. It is one sound however many worms tunnel (two
    /// land creatures can be awake): the sound goes to the one nearest the listener, and moves to another only once that
    /// one is nearer by <see cref="SwitchNearer"/>, so two worms passing each other never make it jump back and forth. It is
    /// silent lying in wait, while it waits under the ground and once it comes up (its rise has its own sound, the ground
    /// heaving first, which is its tell). Plain C#, no Unity types.
    /// </summary>
    public static class TunnelSound
    {
        public const string Event = "creature.ambusher.tunnel";
        /// <summary>Its level while it tunnels without moving (held at the edge of its sand, turning, or stopped short).</summary>
        public const double Least = 0.45;
        /// <summary>Seconds from silence to full level as it starts tunnelling, and from full level to silence once it stops.</summary>
        public const double FadeIn = 0.25, FadeOut = 0.35;
        /// <summary>Its pitch tunnelling at a standstill, and at full pace (<see cref="AmbusherRules.tunnelPace"/>).</summary>
        public const double PitchStill = 0.92, PitchFull = 1.06;
        /// <summary>Metres nearer the listener another tunnelling worm must be before the sound moves to it.</summary>
        public const double SwitchNearer = 2.0;

        /// <summary>How fast it goes under the ground as a share of its pace, 0 to 1.</summary>
        public static double Share(double speed, double pace)
        {
            if (!(pace > 0.0) || !(speed > 0.0)) return 0.0;
            return Math.Min(1.0, speed / pace);
        }

        /// <summary>The level it is heading for: nothing unless it tunnels; tunnelling, from <see cref="Least"/> still to 1 at full pace.</summary>
        public static double Target(bool tunnelling, double speed, double pace)
        {
            if (!tunnelling) return 0.0;
            return Least + (1.0 - Least) * Share(speed, pace);
        }

        /// <summary>
        /// Seconds from full level to silence once it comes up (Ralph loop pass 16's design review): quicker than any other
        /// stop, so the rise's own heave, its tell, is heard clear of the grind.
        /// </summary>
        public const double RiseFadeOut = 0.12;

        /// <summary>One frame's step toward the level it is heading for: up at most 1 / <see cref="FadeIn"/> a second, down at most 1 / <see cref="FadeOut"/>.</summary>
        public static double Ease(double level, double target, double dt) => Ease(level, target, dt, FadeOut);

        /// <summary>The same, fading out over <paramref name="fadeOut"/> seconds (<see cref="RiseFadeOut"/> as it comes up).</summary>
        public static double Ease(double level, double target, double dt, double fadeOut)
        {
            if (!(dt > 0.0)) return level;
            if (target > level) return Math.Min(target, level + dt / FadeIn);
            return Math.Max(target, level - (fadeOut > 0.0 ? dt / fadeOut : 1.0));
        }

        /// <summary>The fade out for a mode: <see cref="RiseFadeOut"/> as it comes up, <see cref="FadeOut"/> otherwise.</summary>
        public static double FadeOutFor(AmbusherMode mode) => mode == AmbusherMode.Rise ? RiseFadeOut : FadeOut;

        /// <summary>
        /// Its pitch at a level: <see cref="PitchStill"/> at <see cref="Least"/> or under (fading out keeps the pitch it had
        /// at a standstill), <see cref="PitchFull"/> at full level.
        /// </summary>
        public static double Pitch(double level)
        {
            double share = Math.Max(0.0, Math.Min(1.0, (level - Least) / (1.0 - Least)));
            return PitchStill + (PitchFull - PitchStill) * share;
        }

        /// <summary>
        /// Whether a worm takes the one sound from the worm sounding it (each worm's distance from the listener, eased
        /// level and the level it is heading for, <see cref="Target"/>). A worm that has stopped tunnelling never takes it,
        /// and with nobody sounding it a tunnelling worm does. From one that has stopped and is fading out, it takes it once
        /// its own fade-in has come up to that one's level, so the grind never dips between them. From one still tunnelling,
        /// only once it is <see cref="SwitchNearer"/> nearer the listener, and not while it is still fading in under that
        /// one's level (Ralph loop pass 16's Unity review: taking it at almost nothing dropped the grind out for a moment).
        /// </summary>
        public static bool Takes(double myFrom, double myLevel, double myTarget, double theirFrom, double theirLevel, double theirTarget)
        {
            if (!(myTarget > 0.0)) return false;
            if (!(theirLevel > 0.0)) return true;
            if (!(theirTarget > 0.0)) return myLevel >= theirLevel;
            return myFrom < theirFrom - SwitchNearer && (myLevel >= theirLevel || myLevel >= myTarget);
        }

        /// <summary>
        /// Whether the player looks toward a worm, along the ground, within <see cref="FacedWithin"/> degrees and
        /// <see cref="FacedRange"/> metres: what the playtest log counts as a tunnelling worm noticed before it came up.
        /// <paramref name="lookX"/>, <paramref name="lookZ"/> is where the player looks and <paramref name="toX"/>,
        /// <paramref name="toZ"/> the way to the worm, both along the ground.
        /// </summary>
        public static bool Faces(double lookX, double lookZ, double toX, double toZ)
        {
            double look = Math.Sqrt(lookX * lookX + lookZ * lookZ), to = Math.Sqrt(toX * toX + toZ * toZ);
            if (look < 1e-6 || to < 1e-6 || to > FacedRange) return false;
            return (lookX * toX + lookZ * toZ) / (look * to) >= Math.Cos(FacedWithin * Math.PI / 180.0);
        }

        /// <summary>The playtest log's "faced": within this many degrees of where the player looks.</summary>
        public const double FacedWithin = 30.0;
        /// <summary>The playtest log's "faced": no further than this, in metres (further than it follows anyone, 26).</summary>
        public const double FacedRange = 30.0;
    }
}
