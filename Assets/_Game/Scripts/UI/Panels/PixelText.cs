using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public static class PixelText
    {
        public const int NativePointSize = 16;
        public static string Normalize(string value) => string.IsNullOrEmpty(value) ? value : value.Normalize(NormalizationForm.FormC);
        public static void Set(TMP_Text label, string value)
        {
            if (label) label.SetText(Normalize(value));
        }
        public static void Set(Text label, string value)
        {
            if (label) label.text = Normalize(value);
        }
    }
}
