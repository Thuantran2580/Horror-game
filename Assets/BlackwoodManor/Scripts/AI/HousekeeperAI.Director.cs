using Blackwood.Core;
using Blackwood.Items;
using Blackwood.Net;
using Blackwood.Story;
using UnityEngine;

namespace Blackwood.AI
{
    public partial class HousekeeperAI
    {
        private HorrorDirector director = new HorrorDirector();
        private HorrorDirector.TargetReason targetReason;
        private BlackwoodAIConfig DirectorConfig => M0SliceController.Instance?.AIConfig;
        public float Tension => director.Tension;
        public float PatrolSpeedFactor => director.PatrolSpeed * CoopFactors.Speed;
        public float PatrolRestFactor => director.PatrolRest * CoopFactors.Rest;
        public float NearbyVisitChance => director.NearbyVisitChance;
        public HorrorDirector.TargetReason TargetReason => targetReason;

        public HorrorDirector.Coop CoopFactors
        {
            get
            {
                var settings = DirectorConfig;
                int count = 0;
                if (CoopServer)
                    foreach (var proxy in NetPlayerProxy.ActiveProxies)
                        if (proxy != null && proxy.IsSpawned) count++;
                return HorrorDirector.ForParty(settings != null ? count : 0,
                    settings == null ? default : new HorrorDirector.Coop(settings.coopSpeed, settings.coopHearing,
                        settings.coopSight, settings.coopRest, settings.coopBlind));
            }
        }

        private void TickDirector(Perception current)
        {
            var settings = DirectorConfig;
            if (settings == null) return;
            int alive = 0, party = 0;
            float battery = 1f;
            if (CoopServer)
            {
                foreach (var proxy in NetPlayerProxy.ActiveProxies)
                {
                    if (proxy == null || !proxy.IsSpawned) continue;
                    party++;
                    if (proxy.IsDown) continue;
                    alive++;
                    battery = Mathf.Min(battery, proxy.FlashlightCharge);
                }
            }
            else
            {
                party = 1;
                alive = killing ? 0 : 1;
                battery = BatteryPool.Instance != null ? BatteryPool.Instance.Fraction(CellType.D) : 1f;
            }
            director.Tick(Time.deltaTime, current.seesPlayer,
                current.seesPlayer && current.distanceToPlayer <= config.killRange + 2f, alive, party, battery,
                settings.patrolSpeedRange, settings.patrolRestRange, settings.nearbyVisitChance);
        }

        private float PartnerDistance(NetPlayerProxy candidate)
        {
            foreach (var other in NetPlayerProxy.ActiveProxies)
                if (other != null && other != candidate && other.IsSpawned && !other.IsDown)
                    return Vector3.Distance(other.transform.position, candidate.transform.position);
            return 0f;
        }

        private int PreferNearbyWaypoint(int scheduled)
        {
            if (scheduled < 0 || waypoints == null || scheduled >= waypoints.Length ||
                UnityEngine.Random.value >= director.NearbyVisitChance) return scheduled;

            Transform nearby = player != null && HidingSpot.Current == null ? player.transform : null;
            if (CoopServer)
            {
                nearby = null;
                float nearest = float.PositiveInfinity;
                foreach (var proxy in NetPlayerProxy.ActiveProxies)
                {
                    if (proxy == null || !CanHunt(proxy)) continue;
                    float distance = (proxy.transform.position - transform.position).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearby = proxy.transform;
                    nearest = distance;
                }
            }
            if (nearby == null || IsInHaleForbidden(nearby.position, 0.25f)) return scheduled;
            int pick = scheduled;
            float best = 64f;
            for (int i = 0; i < waypoints.Length; i++)
            {
                var wp = waypoints[i];
                if (i == wpIndex || wp == null || IsCourtyardWaypoint(i) != IsCourtyardWaypoint(scheduled) ||
                    Mathf.Abs(wp.position.y - nearby.position.y) > 1.6f) continue;
                float distance = (wp.position - nearby.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                pick = i;
            }
            return pick;
        }
    }
}
