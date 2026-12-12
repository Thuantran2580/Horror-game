using UnityEngine;

namespace Blackwood.AI.RL
{
    public delegate bool ProjectPeakeDestination(Vector3 position, out Vector3 projected);

    public interface IPeakeNavigator
    {
        void Observe(float dt, bool seesPlayer, Vector3 playerPosition, float lightExposure,
            bool lightImmune, bool stunned);
        void Hear(Vector3 position, float radius);
        bool TryChooseDestination(HousekeeperState state, ProjectPeakeDestination project, out Vector3 destination);
    }
}
