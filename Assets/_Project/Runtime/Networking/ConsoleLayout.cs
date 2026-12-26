using UnityEngine;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    internal abstract class ConsoleLayout
    {
        protected readonly Font font;
        protected ConsoleLayout(Font font) => this.font = font;

        protected static void Click(RectTransform rect, UnityEngine.Events.UnityAction action)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(action);
        }

        protected static RectTransform Box(Transform parent, string name, float x,float y,float w,float h,Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);
            image.color = color;
            image.rectTransform.anchoredPosition = new Vector2(x,y);
            image.rectTransform.sizeDelta = new Vector2(w,h);
            return image.rectTransform;
        }

        protected Text Write(Transform parent,string value,int x,int y,int width,int size,Color color)
        {
            var text = new GameObject("Readout",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent,false);
            text.rectTransform.anchoredPosition = new Vector2(x,y);
            text.rectTransform.sizeDelta = new Vector2(width,46);
            text.alignment = TextAnchor.MiddleCenter;
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }
    }
}
