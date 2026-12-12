using System;

namespace Blackwood.AI
{
    /// <summary>Đo nhịp căng thẳng và trả hệ số, độc lập với Unity và mạng.</summary>
    public sealed class HorrorDirector
    {
        public struct Coop
        {
            public readonly float Speed, Hearing, Sight, Rest, Blind;

            public Coop(float speed, float hearing, float sight, float rest, float blind)
            {
                Speed = speed;
                Hearing = hearing;
                Sight = sight;
                Rest = rest;
                Blind = blind;
            }
        }

        public enum TargetReason { Nearest, Louder, Isolated }

        public float Tension { get; private set; }
        public float PatrolSpeed { get; private set; } = 1f;
        public float PatrolRest { get; private set; } = 1f;
        public float NearbyVisitChance { get; private set; }

        private float nearMissPressure;
        private float timeSinceEncounter;
        private bool wasClose;
        private static float Unit(float value) => Math.Max(0f, Math.Min(1f, value));

        public void Tick(float dt, bool encounter, bool close, int alive, int partySize, float battery,
                         float speedRange, float restRange, float visitChance)
        {
            timeSinceEncounter = encounter ? 0f : timeSinceEncounter + dt;
            nearMissPressure = Math.Max(0f, nearMissPressure - dt / 75f);
            if (close && !wasClose) nearMissPressure = Unit(nearMissPressure + 0.28f);
            wasClose = close;
            float missing = partySize > 0 ? Unit(1f - (float)alive / partySize) : 0f;
            float target = Unit(0.45f * (1f - timeSinceEncounter / 90f) + nearMissPressure
                              + 0.22f * missing + 0.20f * (1f - Unit(battery)));
            Tension += (target - Tension) * Unit(dt / 4f);

            float adjustment = 1f - 2f * Tension;
            PatrolSpeed = 1f + adjustment * Math.Max(0f, Math.Min(0.15f, speedRange));
            PatrolRest = 1f - adjustment * Unit(restRange);
            NearbyVisitChance = Unit(visitChance) * Unit(timeSinceEncounter / 90f) * (1f - Tension);
        }

        public static Coop ForParty(int count, Coop configured) =>
            count >= 2 ? configured : new Coop(1f, 1f, 1f, 1f, 1f);

        public static TargetReason Reason(float partnerDistance, float isolationThreshold, float recentNoise) =>
            partnerDistance > isolationThreshold ? TargetReason.Isolated :
            recentNoise > 0f ? TargetReason.Louder : TargetReason.Nearest;

        public static bool Prefer(TargetReason challenger, float challengerNoise, float challengerDistance,
                                  TargetReason incumbent, float incumbentNoise, float incumbentDistance)
        {
            if (challenger != incumbent) return (int)challenger > (int)incumbent;
            if (challengerNoise != incumbentNoise) return challengerNoise > incumbentNoise;
            return challengerDistance < incumbentDistance;
        }
    }
}
