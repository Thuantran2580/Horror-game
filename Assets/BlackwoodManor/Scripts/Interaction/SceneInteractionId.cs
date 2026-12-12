using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackwood.Interaction
{
    /// <summary>Đường dẫn theo tên và thứ tự giữa các đối tượng trùng tên, kể cả đối tượng đang ẩn.</summary>
    public static class SceneInteractionId
    {
        public static string For(IInteractable target)
        {
            if (!(target is MonoBehaviour component) || !component) return null;
            var segments = new Stack<string>();
            var roots = component.gameObject.scene.GetRootGameObjects();
            for (var node = component.transform; node != null; node = node.parent)
            {
                int occurrence = 0;
                var parent = node.parent;
                int count = parent != null ? parent.childCount : roots.Length;
                for (int i = 0; i < count; i++)
                {
                    var sibling = parent != null ? parent.GetChild(i) : roots[i].transform;
                    if (sibling == node) break;
                    if (sibling.name == node.name) occurrence++;
                }
                segments.Push(occurrence + ":" + Uri.EscapeDataString(node.name));
            }
            int index = Array.IndexOf(component.GetComponents<IInteractable>(), target);
            return index + "/" + string.Join("/", segments);
        }

        public static IInteractable Resolve(string id, Scene scene)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 2048 || !scene.IsValid() || !scene.isLoaded) return null;
            var parts = id.Split('/');
            if (parts.Length < 2 || !int.TryParse(parts[0], out int index) || index < 0) return null;
            Transform node = null;
            var roots = scene.GetRootGameObjects();
            for (int part = 1; part < parts.Length; part++)
            {
                var token = parts[part];
                int split = token.IndexOf(':');
                if (split < 1 || !int.TryParse(token.Substring(0, split), out int occurrence) || occurrence < 0)
                    return null;
                string name = Uri.UnescapeDataString(token.Substring(split + 1));
                var parent = node;
                node = null;
                int count = parent != null ? parent.childCount : roots.Length;
                for (int i = 0; i < count; i++)
                {
                    var child = parent != null ? parent.GetChild(i) : roots[i].transform;
                    if (child.name != name || occurrence-- > 0) continue;
                    node = child;
                    break;
                }
                if (node == null) return null;
            }
            var interactables = node.GetComponents<IInteractable>();
            return index < interactables.Length ? interactables[index] : null;
        }
    }
}
