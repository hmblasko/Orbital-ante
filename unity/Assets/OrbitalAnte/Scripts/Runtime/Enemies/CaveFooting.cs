using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Dismemberment;
using OrbitalAnte.Planets;
using OrbitalAnte.Space;
using UnityEngine;

namespace OrbitalAnte.Enemies
{
    /// <summary>
    /// Standing in a cave network: "up" is away from the middle of the body, the floor is found by feel (the cave's
    /// walls are solid) or else by the network's own shape, strolling keeps to the camp's room, and going anywhere
    /// else follows the network's passages (<see cref="CaveNetwork.NextStep"/>) instead of walking into the rock.
    /// Places are remembered in the body's own space, like <see cref="PlanetFooting"/>.
    /// </summary>
    public sealed class CaveFooting : Footing
    {
        readonly Transform _body;
        readonly PlanetSurface _surface;
        readonly CaveNetwork _network;
        readonly int _room;
        // One camp shares this footing, and each member is going somewhere of its own (cover, a flank), so a few
        // routes are remembered, each found again by where it starts and ends.
        const int Routes = 8;
        readonly Vector3[] _routeFrom = new Vector3[Routes], _routeTo = new Vector3[Routes], _routeStep = new Vector3[Routes];
        readonly float[] _routeAt = { -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f };   // below 0: never planned
        /// <summary>Every route plan through a network (soldiers' and the cave creatures'), for the profiler on the Deck.</summary>
        static readonly Unity.Profiling.ProfilerMarker PlanMarker = new Unity.Profiling.ProfilerMarker("OA.Cave.Plan");

        public CaveFooting(Transform body, PlanetSurface surface, CaveNetwork network, int room)
        {
            _body = body;
            _surface = surface;
            _network = network;
            _room = room;
        }

        public CaveNetwork Network => _network;
        public int Room => _room;
        public override bool IsFlat => false;

        /// <summary>
        /// Only one walks with this footing (a cave creature, Ralph loop pass 11's Deck review): its one route is worked out
        /// again when its step is reached, when where it is going has moved a couple of metres or when a second has gone by,
        /// never because it has itself gone on along the route (a camp's members share their footing, and theirs are told
        /// apart by where each starts, so for them a walker that has moved is planned for again).
        /// </summary>
        public bool OneWalker;

        /// <summary>
        /// For a <see cref="OneWalker"/> (Ralph loop pass 12): its last plan found nothing between it and where it was going,
        /// so the step it was given is that place itself as it was then, and that plan is still fresh (a second old at
        /// most, for a place within 2 m of where it last asked to go: with no plan free on a frame, an old one is handed
        /// back, and it says nothing of where the place has gone since; Ralph loop pass 12's Unity review): it may head
        /// for where the place is now.
        /// </summary>
        public bool StraightThere => OneWalker && _routeAt[0] >= 0f && (_routeStep[0] - _routeTo[0]).sqrMagnitude < 1e-6f
                                     && Time.time - _routeAt[0] < 1f && (_askedTo - _routeTo[0]).sqrMagnitude < 4f;

        /// <summary>Where its one walker last asked to go (held in the body's space).</summary>
        Vector3 _askedTo;

        public override Vector3 Up(Vector3 at)
        {
            Vector3 up = at - _body.position;
            return up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up;
        }

        public override bool Ground(Vector3 at, Vector3 up, out Vector3 point)
        {
            if (base.Ground(at, up, out point)) return true;
            Vec3d local = SpaceConvert.ToVec3d(_body.InverseTransformPoint(at));
            if (_network.FeetAt(local, out Vec3d floor))
            {
                point = _body.TransformPoint(SpaceConvert.ToVector3(floor));
                return true;
            }
            // Out of the cave altogether (it walked out of a way in): the ground outside.
            Vec3d dir = local.Normalized;
            if (!_network.InsideAir(local, 1.5))
            {
                point = _body.TransformPoint(SpaceConvert.ToVector3(dir * _surface.GroundRadius(dir)));
                return true;
            }
            point = at;
            return false;
        }

        /// <summary>
        /// True if one can walk straight from one point to another in the cave's air (no wall, pit or other level
        /// in between). Points are in world space, at the feet.
        /// </summary>
        public bool WalkClear(Vector3 a, Vector3 b)
        {
            Vec3d la = SpaceConvert.ToVec3d(_body.InverseTransformPoint(a)), lb = SpaceConvert.ToVec3d(_body.InverseTransformPoint(b));
            // ClearBetween wants points in the air a little above the floor.
            la += la.Normalized * 1.0;
            lb += lb.Normalized * 1.0;
            return _network.InsideAir(lb, 0.3) && _network.ClearBetween(la, lb);
        }

        /// <summary>A spot on the floor of the camp's room, in world space.</summary>
        public Vector3 InRoom(double angle, double fraction)
        {
            return _body.TransformPoint(SpaceConvert.ToVector3(_network.RoomFloorPoint(_room, angle, fraction)));
        }

        public override Vector3 WanderPoint(SeededRandom rng, Bounds area, Vector3 from)
        {
            return InRoom(rng.NextDouble() * Mathf.PI * 2f, 0.15 + 0.7 * rng.NextDouble());
        }

        public override Vector3 Toward(Vector3 from, Vector3 destination)
        {
            // Kept in the body's own space, so the world turning under it or a recentre never makes it stale.
            Vector3 fromHere = _body.InverseTransformPoint(from);
            Vector3 toHere = _body.InverseTransformPoint(destination);
            if (OneWalker) return TowardAlone(fromHere, toHere);
            // This walker's route: the one starting and ending nearest to here (else the oldest is reused).
            int r = 0;
            float bestFit = float.MaxValue, oldest = float.MaxValue;
            int oldestAt = 0;
            for (int i = 0; i < Routes; i++)
            {
                if (_routeAt[i] < oldest) { oldest = _routeAt[i]; oldestAt = i; }
                if (_routeAt[i] < 0f) continue;
                float fit = (fromHere - _routeFrom[i]).sqrMagnitude + (toHere - _routeTo[i]).sqrMagnitude;
                if (fit < bestFit) { bestFit = fit; r = i; }
            }
            bool mine = bestFit < 8f;
            if (!mine) r = oldestAt;
            bool reached = (_routeStep[r] - fromHere).sqrMagnitude <= 0.8f * 0.8f;
            // Worked out again only when the step is reached, either end has moved a couple of metres or a second
            // has gone by: it is a search through the network, and every enemy in a fight asks every frame.
            bool fresh = mine && Time.time - _routeAt[r] < 1f && (fromHere - _routeFrom[r]).sqrMagnitude < 4f && (toHere - _routeTo[r]).sqrMagnitude < 4f;
            if (mine && _routeAt[r] >= 0f && (fresh && !reached || !TakePlan())) return _body.TransformPoint(_routeStep[r]);
            // Somebody else's route is no use: with no plan free this frame, head straight for it for now.
            if (!mine && _routeAt[r] >= 0f && !TakePlan()) return destination;
            _routeAt[r] = Time.time;
            _routeFrom[r] = fromHere;
            _routeTo[r] = toHere;
            using (PlanMarker.Auto()) _routeStep[r] = SpaceConvert.ToVector3(_network.NextStep(SpaceConvert.ToVec3d(fromHere), SpaceConvert.ToVec3d(toHere)));
            return _body.TransformPoint(_routeStep[r]);
        }

        Vector3 TowardAlone(Vector3 fromHere, Vector3 toHere)
        {
            _askedTo = toHere;
            bool planned = _routeAt[0] >= 0f;
            bool reached = (_routeStep[0] - fromHere).sqrMagnitude <= 0.8f * 0.8f;
            bool fresh = planned && Time.time - _routeAt[0] < 1f && (toHere - _routeTo[0]).sqrMagnitude < 4f;
            if (planned && (fresh && !reached || !TakePlan())) return _body.TransformPoint(_routeStep[0]);
            Vec3d from = SpaceConvert.ToVec3d(fromHere);
            Vec3d step;
            using (PlanMarker.Auto()) step = _network.NextStep(from, SpaceConvert.ToVec3d(toHere));
            // A fresh plan that would turn it back while it is still gaining on its step, for the same place, is not
            // taken: at the foot of a bank it cannot climb it would walk circles (CaveStep.KeepsStep).
            if (planned && !reached && (toHere - _routeTo[0]).sqrMagnitude < 4f
                && CaveStep.KeepsStep(from, SpaceConvert.ToVec3d(_routeFrom[0]), SpaceConvert.ToVec3d(_routeStep[0]), step))
                step = SpaceConvert.ToVec3d(_routeStep[0]);
            _routeAt[0] = Time.time;
            _routeFrom[0] = fromHere;
            _routeTo[0] = toHere;
            _routeStep[0] = SpaceConvert.ToVector3(step);
            return _body.TransformPoint(_routeStep[0]);
        }

        /// <summary>At most this many searches through any network a frame, shared by every enemy in every cave.</summary>
        public const int PlansPerFrame = 2;
        static int _planFrame = -1, _plansThisFrame;

        static bool TakePlan()
        {
            if (_planFrame != Time.frameCount) { _planFrame = Time.frameCount; _plansThisFrame = 0; }
            if (_plansThisFrame >= PlansPerFrame) return false;
            _plansThisFrame++;
            return true;
        }

        public override Vector3 Hold(Vector3 world) => _body.InverseTransformPoint(world);
        public override Vector3 Recall(Vector3 held) => _body.TransformPoint(held);
    }
}
