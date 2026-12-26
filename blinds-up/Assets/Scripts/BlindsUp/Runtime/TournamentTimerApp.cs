using System.Collections.Generic;
using BlindsUp.Domain;
using BlindsUp.Infrastructure;
using BlindsUp.Presentation;
using BlindsUp.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BlindsUp.Runtime {
    public class TournamentTimerApp : MonoBehaviour {
        [SerializeField] private List<AudioClip> roundAdvanceClips = new();

        private TournamentTimerPresenter timerPresenter;
        private TournamentTimerView timerView;
        private BlindStructureEditorPresenter editorPresenter;
        private InputSystemUIInputModule inputModule;
        private RectTransform safeAreaRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap() {
            if (FindFirstObjectByType<TournamentTimerApp>() != null) {
                return;
            }

            new GameObject("TournamentTimerApp").AddComponent<TournamentTimerApp>();
        }

        private void Awake() {
            var canvas = CreateCanvas();
            var font = LoadFont();
            var audio = gameObject.AddComponent<TournamentAudio>();
            audio.Initialize(roundAdvanceClips);
            var model = new TournamentTimerModel(new JsonBlindStructureRepository());

            timerView = new TournamentTimerView(canvas, font);
            timerPresenter = new TournamentTimerPresenter(model, timerView, audio);
            var editorView = new BlindStructureEditorView(canvas, font);
            var listView = new BlindStructureListView(canvas, font);
            editorPresenter = new BlindStructureEditorPresenter(model, editorView, listView);
            timerView.editRequested += editorPresenter.EditActive;
            timerView.structuresRequested += editorPresenter.ShowList;
            editorPresenter.closed += () => timerView.SetActive(true);
            editorPresenter.opened += () => timerView.SetActive(false);
        }

        private void Start() {
            EnsureEventSystem();
        }

        private void Update() {
            if (EventSystem.current == null || inputModule == null || !inputModule.isActiveAndEnabled || EventSystem.current.GetComponent<InputSystemUIInputModule>() != inputModule) {
                EnsureEventSystem();
            }

            ApplySafeArea();
            timerPresenter?.Tick(Time.deltaTime);
        }

        private RectTransform CreateCanvas() {
            EnsureEventSystem();
            EnsureAudioListener();

            var canvasObject = new GameObject("BlindsUpCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            var rectTransform = canvasObject.GetComponent<RectTransform>();
            rectTransform.sizeDelta = Vector2.zero;
            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(rectTransform, false);
            UiFactory.Stretch(safeAreaRoot);
            ApplySafeArea();
            return safeAreaRoot;
        }

        private void ApplySafeArea() {
            var area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0 || Screen.width <= 0 || Screen.height <= 0) {
                return;
            }

            var size = new Vector2(Screen.width, Screen.height);
            var min = area.min / size;
            var max = area.max / size;
            if (safeAreaRoot.anchorMin != min || safeAreaRoot.anchorMax != max) {
                safeAreaRoot.anchorMin = min;
                safeAreaRoot.anchorMax = max;
            }
        }

        private void EnsureAudioListener() {
            if (FindFirstObjectByType<AudioListener>() != null) {
                return;
            }

            gameObject.AddComponent<AudioListener>();
        }

        private void EnsureEventSystem() {
            var eventSystems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            EventSystem eventSystem;
            if (eventSystems.Length == 0) {
                eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            }
            else {
                eventSystem = eventSystems[0];
                for (var i = 1; i < eventSystems.Length; i++) {
                    DestroyImmediate(eventSystems[i].gameObject);
                }
            }

            var baseInputModules = eventSystem.GetComponents<BaseInputModule>();
            foreach (var baseInputModule in baseInputModules) {
                if (baseInputModule is InputSystemUIInputModule) {
                    continue;
                }

                DestroyImmediate(baseInputModule);
            }

            EventSystem.current = eventSystem;
            inputModule = eventSystem.GetComponent<InputSystemUIInputModule>() ?? eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            inputModule.enabled = false;
            inputModule.AssignDefaultActions();
            inputModule.pointerBehavior = UIPointerBehavior.SingleUnifiedPointer;
            inputModule.enabled = true;
            inputModule.ActivateModule();
        }

        private Font LoadFont() {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) {
                return font;
            }

            return Font.CreateDynamicFontFromOSFont("Arial", 16);
        }
    }
}
