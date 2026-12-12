// A red "!" that pops over a character for a moment, then fades away.

using UnityEngine;

namespace Escape4Now.Audio
{
    //Used by the Monster's easter egg when a survivor is close as its turn starts.
    public sealed class AlertMark : MonoBehaviour
    {
        //Seconds to pop in, stay, and fade out.
        private const float PopTime = 0.12f;
        private const float StayTime = 0.9f;
        private const float FadeTime = 0.3f;
        //Above every map sprite and character.
        private const int SortingOrder = 2000;
        private static readonly Color Red = new Color(0.95f, 0.18f, 0.2f);

        //What the mark floats over and the camera it turns to face.
        private Transform target;
        private Camera view;
        //The red mark and its black outline.
        private TextMesh mark, shadow;
        //Seconds since it appeared, for the pop and the fade.
        private float age;
        //How far above the target's feet it sits.
        private float lift;

        //Shows the mark over target, turned to face the camera that draws the map.
        public static void Show(Transform target, Camera view)
        {
            if (target == null) return;
            var holder = new GameObject("Alert Mark");
            var alert = holder.AddComponent<AlertMark>();
            alert.target = target;
            alert.view = view != null ? view : Camera.main;
            //Just above the top of the character's picture.
            var picture = target.GetComponentInChildren<SpriteRenderer>();
            alert.lift = picture != null ? picture.bounds.max.y - target.position.y + 0.25f : 2f;
            alert.shadow = alert.Letter(Color.black, SortingOrder);
            alert.mark = alert.Letter(Red, SortingOrder + 1);
            alert.Place();
        }

        //One "!" made from the built-in font, so no extra art is needed. The black one sits
        //slightly behind and below as an outline so the red shows on any floor.
        private TextMesh Letter(Color color, int order)
        {
            var go = new GameObject(order == SortingOrder ? "Shadow" : "Mark");
            go.transform.SetParent(transform, false);
            if (order == SortingOrder) go.transform.localPosition = new Vector3(0.07f, -0.07f, 0.01f);
            var text = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.text = "!";
            text.fontSize = 96;
            text.characterSize = 0.2f;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.LowerCenter;
            text.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.material = font.material;
            renderer.sortingOrder = order;
            return text;
        }

        //Follows the target after it moves this frame, then pops in, waits and fades out.
        private void LateUpdate()
        {
            if (target == null)
            {
                Destroy(gameObject);
                return;
            }
            age += Time.unscaledDeltaTime;
            Place();
            //Pops in slightly too big, settles, then fades.
            float pop = age < PopTime ? Mathf.Lerp(0.2f, 1.25f, age / PopTime) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((age - PopTime) / PopTime));
            transform.localScale = Vector3.one * pop;
            float fade = 1f - Mathf.Clamp01((age - PopTime - StayTime) / FadeTime);
            mark.color = new Color(Red.r, Red.g, Red.b, fade);
            shadow.color = new Color(0f, 0f, 0f, fade);
            if (fade <= 0f) Destroy(gameObject);
        }

        //Follows the character and faces the camera.
        private void Place()
        {
            transform.position = target.position + Vector3.up * lift;
            if (view != null) transform.rotation = view.transform.rotation;
        }
    }
}
