using System.Collections.Generic;
using UnityEngine;

namespace MineDemo.Dialogue
{
    [CreateAssetMenu(menuName = "Mine Demo/Dialogue Definition")]
    public sealed class DialogueDefinition : ScriptableObject
    {
        [SerializeField, TextArea(2, 5)] private string[] lines;
        public IReadOnlyList<string> Lines => lines;
        public int LineCount => lines == null ? 0 : lines.Length;
        public static DialogueDefinition Of(params string[] text) { var d = CreateInstance<DialogueDefinition>(); d.lines = text; return d; }
    }
}
