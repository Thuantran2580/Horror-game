using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>Đốm sáng của Ollie: kế thừa StoryChildWisp, giữ nguyên tham chiếu serialize và API cũ.</summary>
    public class M0OllieWisp : StoryChildWisp
    {
        public void Configure(Transform orb, Transform puddle, Light l, Transform[] pts)
        {
            ConfigureWisp(
                key: "ollie",
                orb: orb,
                puddle: puddle,
                l: l,
                pts: pts,
                baseHeight: 1.05f,
                baseScale: 0.20f,
                calmScale: 0.30f,
                hideNearPeake: true,
                wishAtWisp: true,
                baseCol: new Color(0.05f, 0.55f, 1.0f),
                baseEm: new Color(0.04f, 0.72f, 1.75f),
                calmCol: new Color(0.45f, 0.92f, 1.0f),
                calmEm: new Color(0.55f, 1.85f, 2.60f),
                lightCalm: new Color(0.55f, 0.94f, 1.0f),
                relStart: new Color(0.25f, 0.88f, 1.0f));
        }

        protected override void ApplyDefaultTextKeysForChild()
        {
            if (string.IsNullOrEmpty(childKey)) childKey = "ollie";
            base.ApplyDefaultTextKeysForChild();
        }
    }
}
