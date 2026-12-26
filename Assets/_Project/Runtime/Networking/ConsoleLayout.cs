using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace BeyondTheLastStar.Networking
{
    internal abstract class ConsoleLayout
    {
        protected readonly Font font;
        protected ConsoleLayout(Font font) => this.font = font;

        private Text prompt, reply;
        private string command = "", station;
        public bool Active => prompt && prompt.gameObject.activeInHierarchy;

        protected void Terminal(RectTransform root, string id)
        {
            station = id;
            root.localScale = Vector3.one * .91f;
            root.anchoredPosition = new Vector2(0, 31);
            float width = root.sizeDelta.x;
            var tray = Box(root, "Command line", 0, -root.sizeDelta.y / 2 - 33, width, 66, new Color(.008f,.023f,.04f));
            reply = Write(tray,"",0,14,(int)width-42,14,Color.white);
            prompt = Write(tray,"",0,-14,(int)width-42,16,new Color(.35f,.94f,.83f));
            prompt.alignment = reply.alignment = TextAnchor.MiddleLeft;
            prompt.rectTransform.sizeDelta = reply.rectTransform.sizeDelta = new Vector2(width-42,30);
            root.gameObject.SetActive(false);
        }

        protected void Visible(RectTransform root, bool open)
        {
            if (open && !root.gameObject.activeSelf)
            {
                command = "";
                reply.text = "Type help for commands. Enter to run. Esc to leave.";
            }
            root.gameObject.SetActive(open);
        }

        public void Type(char c)
        {
            if (command.Length < 40 && (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '.'))
                command += char.ToLowerInvariant(c);
        }

        public void Read(Keyboard keyboard)
        {
            if (keyboard != null)
            {
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    if (command.Trim().Length > 0) reply.text = Execute(command.Trim());
                    command = "";
                }
                else if (keyboard.backspaceKey.wasPressedThisFrame && command.Length > 0)
                    command = command.Substring(0, command.Length - 1);
            }
            prompt.text = "crew@" + station + "  >  " + command + "_";
        }

        protected abstract string Execute(string key);

        protected static void Click(RectTransform rect, UnityEngine.Events.UnityAction action)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                EventSystem.current.SetSelectedGameObject(null);
                action();
            });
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
