using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class ItemDetailPresentation : MonoBehaviour
    {
        public ItemDescriptionDisplay view;
        public ItemDetailMotion motion;
        public Button close,dropOne,dropStack;
        public ScrollRect body;
        public RectTransform descriptionHeading,attributeHeading,durability;
        public TMP_Text durabilityText,scrollHint,readOnlyHint;
        public Image durabilityFill,placeholder;
        public RectTransform iconWell;
        bool hasDurability;
        int currentWear,maxWear;
        Vector3 originalScale;
        bool scaleCaptured;
        void OnEnable(){if(view)RefreshLayout();}
        public void ContentChanged()
        {
            hasDurability=false;RefreshLayout();if(motion)motion.ContentChanged();
        }
        public void SetDurability(int current,int maximum)
        {
            maxWear=Mathf.Max(0,maximum);currentWear=Mathf.Clamp(current,0,maxWear);hasDurability=maxWear>0;
            RefreshLayout();
        }
        public void RefreshLayout()
        {
            if(!view||!body)return;
            view.itemName.fontSize=32;if(view.itemName.GetPreferredValues(view.itemName.text).x>view.itemName.rectTransform.rect.width)view.itemName.fontSize=24;
            if(placeholder)placeholder.enabled=!view.icon.sprite;
            if(view.icon.sprite)
            {
                Vector2 size=view.icon.sprite.rect.size;float extent=Mathf.Max(size.x,size.y);
                float scale=extent<=64?Mathf.Max(1,Mathf.Floor(64/extent)):1/Mathf.Ceil(extent/64);
                view.icon.rectTransform.sizeDelta=size*scale;
            }
            view.weight.text=Compact(view.weight.text);
            float viewportHeight=hasDurability?128:168;
            ((RectTransform)body.transform).anchoredPosition=new Vector2(0,hasDurability?-46:-18);
            ((RectTransform)body.transform).sizeDelta=new Vector2(392,viewportHeight);body.viewport.sizeDelta=new Vector2(384,viewportHeight);
            if(body.verticalScrollbar)((RectTransform)body.verticalScrollbar.transform).sizeDelta=new Vector2(4,viewportHeight-12);
            float y=0;
            void Place(RectTransform r,float height){r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.pivot=new Vector2(.5f,1);r.anchoredPosition=new Vector2(0,-y);r.sizeDelta=new Vector2(368,height);y+=height;}
            Place(descriptionHeading,24);
            if(string.IsNullOrWhiteSpace(view.description.text))view.description.text="Chưa có mô tả.";
            Place(view.description.rectTransform,Mathf.Max(32,view.description.GetPreferredValues(view.description.text,368,0).y));y+=12;
            bool attributes=!string.IsNullOrWhiteSpace(view.stats.text);
            attributeHeading.gameObject.SetActive(attributes);view.stats.gameObject.SetActive(attributes);
            if(attributes){Place(attributeHeading,24);Place(view.stats.rectTransform,Mathf.Max(32,view.stats.GetPreferredValues(view.stats.text,368,0).y));y+=12;}
            durability.gameObject.SetActive(hasDurability);
            if(hasDurability)
            {
                durabilityText.text=$"{currentWear} / {maxWear}";
                durabilityFill.fillAmount=currentWear/(float)maxWear;
                durabilityFill.color=currentWear/(float)maxWear<.25f?new Color32(191,107,81,255):new Color32(150,179,116,255);
            }
            body.content.sizeDelta=new Vector2(384,Mathf.Max(body.viewport.rect.height,y));
            body.StopMovement();body.verticalNormalizedPosition=1;
            if(scrollHint)scrollHint.gameObject.SetActive(y>body.viewport.rect.height+1);
            if(readOnlyHint)readOnlyHint.gameObject.SetActive(!dropOne.gameObject.activeSelf&&!dropStack.gameObject.activeSelf);
        }
        static string Compact(string value)
        {
            value=value??"";foreach(string prefix in new[]{"Khối lượng:","Khối lượng", "Nặng "})
                if(value.StartsWith(prefix,System.StringComparison.OrdinalIgnoreCase))return value.Substring(prefix.Length).Trim();
            return value;
        }
        public void PlaceNear(Vector2 screen,Canvas canvas)
        {
            if(!canvas||!(transform.parent is RectTransform area))return;
            var r=(RectTransform)transform;
            if(!scaleCaptured){originalScale=r.localScale;scaleCaptured=true;}
            float fit=Mathf.Min(1,(area.rect.width-16)/(r.rect.width*Mathf.Abs(originalScale.x)),(area.rect.height-16)/(r.rect.height*Mathf.Abs(originalScale.y)));
            r.localScale=originalScale*fit;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(area,screen,camera,out var at))return;
            Vector2 size=Vector2.Scale(r.rect.size,new Vector2(Mathf.Abs(r.localScale.x),Mathf.Abs(r.localScale.y)));
            Vector2 middle=at+new Vector2(size.x*.5f+14,-size.y*.5f-14);
            if(middle.x+size.x*.5f>area.rect.xMax-8)middle.x=at.x-size.x*.5f-14;
            if(middle.y-size.y*.5f<area.rect.yMin+8)middle.y=at.y+size.y*.5f+14;
            middle.x=Mathf.Clamp(middle.x,area.rect.xMin+size.x*.5f+8,area.rect.xMax-size.x*.5f-8);
            middle.y=Mathf.Clamp(middle.y,area.rect.yMin+size.y*.5f+8,area.rect.yMax-size.y*.5f-8);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=middle-area.rect.center;
        }
    }
}
