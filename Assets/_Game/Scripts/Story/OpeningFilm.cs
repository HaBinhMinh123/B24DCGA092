using System;
using System.Collections;
using System.Reflection;
using MineDemo.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.World
{
    public sealed class OpeningFilm : MonoBehaviour
    {
        public const string Music = "Ambience/Opening";
        public static OpeningFilm Current { get; private set; }
        public bool Playing { get; private set; }
        public bool Skipped { get; private set; }
        public int ShotIndex { get; private set; } = -1;
        public int ShotsShown { get; private set; }
        public string ShotName => shot != null ? shot.name : "";
        public float ShotTime => time;
        public int VoicesPlayed { get; private set; }
        public string LastVoice { get; private set; }
        public string Caption => caption != null && captionGroup.alpha > .01f ? caption.text : "";
        public Camera ShotCamera { get; private set; }
        public float SpeedForChecks = 1;

        private struct Beat { public string shot, caption; public float captionEnd; public (float at, string voice)[] voices; }
        private const string Elder = "Npc/ElderTalk", Villager = "Npc/Talk";
        private static readonly Beat[] Beats =
        {
            new Beat { shot = "RainyNightBaby", caption = "Một đêm mưa, có ai đó để lại một đứa bé trước hiên nhà ông bà.", captionEnd = 7, voices = new[] { (9.6f, Elder), (11.6f, Villager) } },
            new Beat { shot = "ChildhoodGrowingUp", caption = "Ông bà nuôi đứa bé khôn lớn.", captionEnd = 5 },
            new Beat { shot = "ChildhoodArchery", caption = "Ông dạy cháu bắn cung trong rừng.", captionEnd = 3.2f, voices = new[] { (.9f, Elder) } },
            new Beat { shot = "ChildhoodBullseye", voices = new[] { (1.4f, Villager) } },
            new Beat { shot = "ChildhoodHeadPat", voices = new[] { (.5f, Villager), (1.8f, Elder) } },
            new Beat { shot = "ChildhoodHomewardNight", caption = "Những tối hai ông cháu cùng nhau về nhà.", captionEnd = 3.2f, voices = new[] { (1.2f, Elder) } },
            new Beat { shot = "ChildhoodKitchen", caption = "Bà dạy cháu nấu những món ăn đầu tiên.", captionEnd = 3.2f, voices = new[] { (.7f, Villager), (2.1f, Villager) } },
            new Beat { shot = "InvitationLetter", caption = "Rồi một ngày, ông nhận được một lá thư từ bên kia biển.", captionEnd = 3 },
            new Beat { shot = "GrandfatherDeparture", caption = "Ông lên đường vượt biển, hứa sẽ trở về.", captionEnd = 5.6f, voices = new[] { (1.1f, Elder), (3.4f, Villager) } },
            new Beat { shot = "TenYearsLater" },
            new Beat { shot = "TenYearsLetter" },
        };

        private GameObject[] shots = Array.Empty<GameObject>();
        private TMP_FontAsset font;
        private GameObject shot;
        private MonoBehaviour driver;
        private MethodInfo sample;
        private float duration, time, secondVoiceAt = -1;
        private Beat beat;
        private int voiceCue;
        private TMP_Text speakerLabel, dialogueLabel;
        private CanvasGroup bubble, fade, captionGroup;
        private TextMeshProUGUI caption, hint;
        private string lastLine;
        private bool next, skip;

        public static OpeningFilm Begin(GameObject[] shots, TMP_FontAsset font)
        {
            var go = new GameObject("Opening Film");
            var film = go.AddComponent<OpeningFilm>();
            film.shots = shots ?? Array.Empty<GameObject>(); film.font = font;
            film.BuildOverlay();
            Current = film;
            return film;
        }

        public void Next() => next = true;
        public void Skip() { skip = true; Skipped = true; }

        private void OnDestroy() { if (Current == this) Current = null; }

        private void Update()
        {
            var k = Keyboard.current;
            if (!Playing || k == null) return;
            if (k.escapeKey.wasPressedThisFrame) Skip();
            else if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) Next();
        }

        public IEnumerator Run()
        {
            Playing = true;
            GameAudio.SetAmbience(Music, true);
            fade.alpha = 1;
            for (int i = 0; i < shots.Length && !skip; i++)
            {
                if (shots[i] == null) continue;
                Load(i);
                if (ShotsShown == 0) while (SceneTransition.IsLoading && !skip) yield return null;
                ShotsShown++;
                next = false;
                for (float f = 0; f < .5f && !skip && !next; f += Time.unscaledDeltaTime) { Advance(Time.unscaledDeltaTime * SpeedForChecks); fade.alpha = 1 - f / .5f; yield return null; }
                fade.alpha = 0;
                while (time < duration && !next && !skip) { Advance(Time.unscaledDeltaTime * SpeedForChecks); yield return null; }
                float out1 = skip ? .25f : .45f, a0 = fade.alpha;
                for (float f = 0; f < out1; f += Time.unscaledDeltaTime) { fade.alpha = Mathf.Lerp(a0, 1, f / out1); captionGroup.alpha *= .85f; yield return null; }
                fade.alpha = 1;
                Unload();
            }
            Unload();
            Playing = false;
            GameAudio.SetAmbience(GameAudio.AmbienceFor(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
            hint.gameObject.SetActive(false); captionGroup.alpha = 0;
            for (float f = 0; f < .7f; f += Time.unscaledDeltaTime) { fade.alpha = 1 - f / .7f; yield return null; }
            Destroy(gameObject);
        }

        private void Advance(float dt)
        {
            time = Mathf.Min(duration, time + dt);
            sample?.Invoke(driver, new object[] { time });
            float captionIn = Mathf.Clamp01((time - .4f) / .5f), captionOut = Mathf.Clamp01((beat.captionEnd - time) / .5f);
            captionGroup.alpha = string.IsNullOrEmpty(beat.caption) ? 0 : Mathf.Min(captionIn, captionOut);
            while (beat.voices != null && voiceCue < beat.voices.Length && time >= beat.voices[voiceCue].at) Voice(beat.voices[voiceCue++].voice);
            if (dialogueLabel != null && bubble != null && bubble.gameObject.activeInHierarchy && !string.IsNullOrEmpty(dialogueLabel.text))
            {
                string speaker = speakerLabel != null ? speakerLabel.text : "", line = speaker + "|" + dialogueLabel.text;
                string voice = speaker.Contains("NG") ? Elder : Villager;
                if (line != lastLine) { lastLine = line; Voice(voice); secondVoiceAt = time + 1.3f; }
                else if (secondVoiceAt > 0 && time >= secondVoiceAt) { secondVoiceAt = -1; Voice(voice); }
            }
        }

        private void Voice(string path)
        {
            if (GameAudio.Play(path)) { VoicesPlayed++; LastVoice = path; }
        }

        private void Load(int index)
        {
            Unload();
            var holder = new GameObject("Opening Shot Holder"); holder.SetActive(false);
            shot = Instantiate(shots[index], holder.transform, false);
            shot.name = shots[index].name;
            ShotIndex = index; time = 0; voiceCue = 0; lastLine = null; secondVoiceAt = -1;
            beat = Array.Find(Beats, b => shot.name.EndsWith(b.shot, StringComparison.Ordinal));
            driver = null; sample = null; duration = 4;
            foreach (var mb in shot.GetComponents<MonoBehaviour>())
            {
                var m = mb.GetType().GetMethod("Sample", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(float) }, null);
                if (m == null) continue;
                driver = mb; sample = m;
                var t = mb.GetType();
                if (t.GetField("Duration", BindingFlags.Public | BindingFlags.Static) is FieldInfo d) duration = Convert.ToSingle(d.GetValue(null));
                if (t.GetField("autoplay") is FieldInfo auto) auto.SetValue(mb, false);
                ShotCamera = t.GetField("shotCamera")?.GetValue(mb) as Camera;
                speakerLabel = t.GetField("speakerLabel")?.GetValue(mb) as TMP_Text;
                dialogueLabel = t.GetField("dialogueLabel")?.GetValue(mb) as TMP_Text;
                bubble = t.GetField("bubbleGroup")?.GetValue(mb) as CanvasGroup;
                break;
            }
            foreach (var child in shot.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
            foreach (var ear in shot.GetComponentsInChildren<AudioListener>(true)) ear.enabled = false;
            if (ShotCamera == null) ShotCamera = shot.GetComponentInChildren<Camera>(true);
            if (ShotCamera != null) { ShotCamera.cullingMask = 1 << 30; ShotCamera.depth = 100; }
            shot.transform.SetParent(null, true);
            Destroy(holder);
            sample?.Invoke(driver, new object[] { 0f });
            if (caption != null) caption.text = beat.caption ?? "";
        }

        private void Unload()
        {
            if (shot != null) Destroy(shot);
            shot = null; driver = null; sample = null; speakerLabel = dialogueLabel = null; bubble = null; ShotCamera = null;
        }

        private void BuildOverlay()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;

            var captionGo = new GameObject("Caption", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            captionGo.transform.SetParent(transform, false);
            var cr = (RectTransform)captionGo.transform; cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(.5f, 0); cr.anchoredPosition = new Vector2(0, 70); cr.sizeDelta = new Vector2(1300, 64);
            captionGo.GetComponent<Image>().color = new Color(0, 0, 0, .55f); captionGo.GetComponent<Image>().raycastTarget = false;
            captionGroup = captionGo.GetComponent<CanvasGroup>(); captionGroup.alpha = 0; captionGroup.blocksRaycasts = false;
            caption = Text(captionGo.transform, 30, new Color(1, .95f, .85f), TextAlignmentOptions.Center);

            var fadeGo = new GameObject("Fade", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            fadeGo.transform.SetParent(transform, false);
            var fr = (RectTransform)fadeGo.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
            fadeGo.GetComponent<Image>().color = Color.black; fadeGo.GetComponent<Image>().raycastTarget = false;
            fade = fadeGo.GetComponent<CanvasGroup>(); fade.blocksRaycasts = false;

            var hintGo = new GameObject("Hint", typeof(RectTransform));
            hintGo.transform.SetParent(transform, false);
            var hr = (RectTransform)hintGo.transform; hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(1, 0); hr.anchoredPosition = new Vector2(-28, 18); hr.sizeDelta = new Vector2(620, 34);
            hint = Text(hintGo.transform, 20, new Color(1, 1, 1, .7f), TextAlignmentOptions.Right);
            hint.text = "Space · cảnh tiếp      Esc · bỏ qua phim";
        }

        private TextMeshProUGUI Text(Transform parent, float size, Color color, TextAlignmentOptions align)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent, false);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            if (font != null) t.font = font;
            t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
    }
}
