using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class ItemDescriptionDisplay : MonoBehaviour
    {
        public Image icon;
        public TMP_Text itemName,metadata,description,stats,weight,price;
        public void SetItem(Sprite sprite,string name,string kind,string text,string attributes,string weightText,string priceText)
        {
            icon.sprite=sprite;icon.enabled=sprite;itemName.text=name??"";
            if(metadata)metadata.text=kind;if(description)description.text=text;if(stats)stats.text=attributes;if(weight)weight.text=weightText;if(price)price.text=priceText;
            var presentation=GetComponent<ItemDetailPresentation>();if(presentation)presentation.ContentChanged();
        }
    }
}
