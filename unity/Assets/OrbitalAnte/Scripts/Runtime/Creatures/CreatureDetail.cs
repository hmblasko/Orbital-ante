using OrbitalAnte.Look;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// The distance at which each creature goes over to its far copy (<see cref="DetailRule"/>; the far copy is
    /// <c>XFar.bytes</c>, written by <c>tools/blender/build_creatures.py</c>). Plain numbers, so the rule tests judge each
    /// far copy from where the game first shows it (<c>CreatureFarCopyTests</c>): the creature classes hand exactly this to
    /// <see cref="ModelDetail"/>. A creature bigger than a person changes further off (the Strider's legs span seven
    /// metres), a small fish sooner, but never before it can take its turn to strike (a Pack biter asks for its turn
    /// from 11.25 m, <see cref="BiterBrain.BidWithin"/>, and comes back to its full model at 12.7 m), so a warning is
    /// always shown on the full model.
    /// </summary>
    public static class CreatureDetail
    {
        /// <summary>The range for a creature of an ordinary size, before <see cref="DetailRule.RangeFor"/> shortens it for a finer body.</summary>
        public static float RangeOf(string model)
        {
            if (model == WalkerLayout.Strider.Model) return DetailRule.BodyRange * 1.6f;
            if (model == WalkerLayout.Sprinter.Model || model == RollerLayout.Model || model == HunterLayout.Model) return DetailRule.BodyRange * 1.1f;
            if (model == BiterLayout.Model) return DetailRule.BodyRange * 0.6f;
            return DetailRule.BodyRange;
        }
    }
}
