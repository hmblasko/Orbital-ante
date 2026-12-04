using System;
using OrbitalAnte.Core;
using OrbitalAnte.Enemies;
using OrbitalAnte.Space;
using UnityEngine;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// A cave network, for a cave creature's brain (Ralph loop pass 11 for the Blind stalker; shared with the Cave hunter
    /// since pass 12): places kept in the world's own space on the floor under them, the way along the passages
    /// (<see cref="CaveFooting.Toward"/>: routes remembered, and the searches shared with every walker in every cave, at most
    /// two a frame; with nothing between, the place as it is now), and whether a strike would go straight (asked again when
    /// the place moves or a fifth of a second has gone). Also the one step every cave creature takes on the network's own
    /// floor (<see cref="Walk"/>).
    /// </summary>
    public sealed class CaveGround : ICaveGround
    {
        /// <summary>
        /// Every line a cave creature tries for a strike or a run back (Ralph loop pass 12's Deck review: the Cave hunter's
        /// search for a line to run back along after a strike tries up to ten). The Profiler sums a frame's calls.
        /// </summary>
        static readonly Unity.Profiling.ProfilerMarker LineMarker = new Unity.Profiling.ProfilerMarker("OA.Cave.Line");

        readonly Transform _me;
        readonly CaveFooting _cave;
        readonly Func<float> _steepest;
        readonly double _climb;
        Vector3 _straightTo;
        float _straightAt = -1f;
        bool _straight;

        /// <param name="me">The creature (its origin on the floor).</param>
        /// <param name="steepest">The steepest floor it walks, asked each time (whatever woke it sets it after the footing).</param>
        /// <param name="climb">How far above or below where its strike ends it still reaches (metres).</param>
        public CaveGround(Transform me, CaveFooting cave, Func<float> steepest, double climb)
        {
            _me = me;
            _cave = cave;
            _steepest = steepest;
            _climb = climb;
        }

        static Vector3 V(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        static Vec3d D(Vector3 v) => new Vec3d(v.x, v.y, v.z);

        public Vec3d Hold(Vec3d here)
        {
            Vec3d held = Held(_cave, _me.TransformPoint(V(here)));
            // On the floor under it, where it can be walked to (a place pulled in to where it roams may be in the air).
            return _cave.Network.FeetAt(held, out Vec3d floor, 4.0) ? floor : held;
        }

        public Vec3d Recall(Vec3d held) => D(_me.InverseTransformPoint(_cave.Recall(SpaceConvert.ToVector3(held))));

        public Vec3d Way(Vec3d place)
        {
            Vector3 to = _me.TransformPoint(V(place));
            Vector3 step = _cave.Toward(_me.position, to);
            // Nothing between when it was planned: it heads for where the place is now, not where it was then (Ralph loop
            // pass 12: a hunter after someone crossing its room ran at where they had been up to a second before).
            return D(_me.InverseTransformPoint(_cave.StraightThere ? to : step));
        }

        public bool Straight(Vec3d place)
        {
            Vector3 to = _cave.Hold(_me.TransformPoint(V(place)));
            if (_straightAt >= 0f && Time.time - _straightAt < 0.2f && (to - _straightTo).sqrMagnitude < 0.25f) return _straight;
            _straightAt = Time.time;
            _straightTo = to;
            // Its own room for a strike (CaveStep.LungeClear), not a person's (the planner's ClearBetween).
            using (LineMarker.Auto())
                _straight = CaveStep.LungeClear(_cave.Network, Held(_cave, _me.position), SpaceConvert.ToVec3d(to), _steepest(), _climb);
            return _straight;
        }

        /// <summary>A point in world space in its world's own space (the network's), as the network's sums want it.</summary>
        public static Vec3d Held(CaveFooting cave, Vector3 world) => SpaceConvert.ToVec3d(cave.Hold(world));

        /// <summary>
        /// One step on a cave network's floor (Ralph loop pass 11, <c>MoveInCave</c>; shared by every cave creature since pass
        /// 12): its floor and walls are the network's own shape, felt for as it goes (<see cref="CaveStep"/>), so it needs none
        /// of the walls' colliders (they are made only near the player). Upright to its world, it turns about the world's up.
        /// The answer is how far it really went, in its own frame after the turn, the climb included, so its body follows the
        /// floor up and down; <paramref name="blocked"/> says the step was refused (a wall, no floor, too steep).
        /// </summary>
        /// <param name="velocity">What its brain asked for, in its own frame (metres a second).</param>
        public static Vector3 Walk(Transform me, CaveFooting cave, Vector3 velocity, double turnRate, float dt, float steepest, out bool blocked)
        {
            blocked = false;
            // Nothing asked of it: nothing is written, so a creature lying still costs its pieces nothing (any write marks
            // everything under it as moved; Ralph loop pass 12's Unity review).
            if (turnRate == 0.0 && velocity.sqrMagnitude <= 1e-12f) return Vector3.zero;
            Vector3 at = me.position, up = cave.Up(at);
            Vector3 ahead = Vector3.ProjectOnPlane(me.forward, up);
            if (ahead.sqrMagnitude < 1e-8f) ahead = Vector3.ProjectOnPlane(-me.up, up);
            Quaternion facing = Quaternion.LookRotation(ahead.normalized, up);
            if (turnRate != 0.0) facing = Quaternion.AngleAxis((float)turnRate * Mathf.Rad2Deg * dt, up) * facing;
            me.rotation = facing;
            Vector3 step = facing * (velocity * dt);
            step -= up * Vector3.Dot(step, up);
            blocked = false;
            if (step.sqrMagnitude <= 1e-12f) return Vector3.zero;
            Vec3d from = Held(cave, at);
            if (CaveStep.Try(cave.Network, from, Held(cave, at + step) - from, steepest, out Vec3d floor) != CaveStepResult.Taken)
            {
                blocked = true;
                return Vector3.zero;
            }
            Vector3 ground = cave.Recall(SpaceConvert.ToVector3(floor));
            me.position = ground;
            return me.InverseTransformDirection(ground - at);
        }
    }
}
