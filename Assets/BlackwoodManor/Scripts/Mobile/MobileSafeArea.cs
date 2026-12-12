using UnityEngine;

namespace Blackwood.Mobile
{
    public sealed class MobileSafeArea : MonoBehaviour
    {
        private RectTransform content;
        private Rect lastArea;
        private Vector2Int lastSize;

        public RectTransform Content
        {
            get
            {
                if (content == null)
                {
                    content = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
                    content.gameObject.layer = gameObject.layer;
                    content.SetParent(transform, false);
                    Apply();
                }
                return content;
            }
        }

        private void LateUpdate()
        {
            if (content != null) Apply();
        }

        private void Apply()
        {
            var size = new Vector2Int(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
            if (size.x < 1 || size.y < 1) return;
            var area = UnityEngine.Device.Screen.safeArea;
            if (area.width <= 0f || area.height <= 0f) area = new Rect(0, 0, size.x, size.y);
            if (area == lastArea && size == lastSize) return;
            lastArea = area;
            lastSize = size;
            content.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
            content.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
            content.offsetMin = content.offsetMax = Vector2.zero;
        }
    }
}
