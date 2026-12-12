using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>
    /// Dữ liệu kịch bản cho từng đứa trẻ (Ollie, Annie, Rosie, Toby, Henry) nhập từ story_data_v11.json.
    /// </summary>
    [CreateAssetMenu(menuName = "Blackwood/Story/Child Spec", fileName = "Child_Spec")]
    public class StoryChildAsset : ScriptableObject
    {
        public string key;
        public string fullName;
        public string shortName;
        public string element;
        public string zone;
        public int age;
        public string trait;
        public string deathDate;
        [TextArea] public string death;
        public string savedFor;
        [TextArea] public string look;
        public List<StoryClueDef> clues = new List<StoryClueDef>();
        [TextArea] public string dream;
        public StoryRelicDef relic = new StoryRelicDef();
        public StoryCounterDef counter = new StoryCounterDef();
        [TextArea] public string action;
        [TextArea] public string help;
        public StoryWishDef wish = new StoryWishDef();
        public string finalAction;
        [TextArea] public string appear;
        public string wisp;
        public string monster;
        public List<string> lines = new List<string>();

        public StoryChildAsset CloneInMemory()
        {
            var clone = CreateInstance<StoryChildAsset>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(this), clone);
            clone.name = name;
            return clone;
        }
    }
}
