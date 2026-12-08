using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
namespace MineDemo.VFX
{
 public sealed class LoadBar : MonoBehaviour
 {
  public Text valueLabel;
  public Image fillImage;
  public void SetLoad(float current,float capacity)
  {
   current=float.IsNaN(current)||float.IsInfinity(current)?0:Mathf.Max(0,current);
   capacity=float.IsNaN(capacity)||float.IsInfinity(capacity)?0:Mathf.Max(0,capacity);
   if(valueLabel)valueLabel.text=current.ToString("0.#",CultureInfo.InvariantCulture)+"/"+(capacity>0?capacity.ToString("0.#",CultureInfo.InvariantCulture):"—")+" kg";
   float ratio=capacity>0?current/capacity:0;
   if(fillImage){fillImage.fillAmount=Mathf.Clamp01(ratio);fillImage.color=ratio>1?new Color32(196,79,57,255):ratio>=.9f?new Color32(220,168,71,255):new Color32(186,155,88,255);}
  }
 }
}
