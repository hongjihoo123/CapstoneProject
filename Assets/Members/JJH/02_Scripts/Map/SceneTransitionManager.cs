using DG.Tweening;
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using Members.KYR._01_Scripts;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Members.JJH._02_Scripts.Map
{
    public class SceneTransitionManager : MonoBehaviour
    {
        [SerializeField] private PlayerInputSO playerInput;
        [SerializeField] private EventChannelSO eventChannel;
        [SerializeField] private CanvasGroup fadeCanvasGroup;
        [SerializeField] private float fadeDuration = 0.5f;

        public EventChannelSO MapChannel => eventChannel;

        private bool isTransitioning;

        private void Awake()
        {
            GameObject root = transform.parent != null ? transform.parent.gameObject : gameObject;
            DontDestroyOnLoad(root);

            fadeCanvasGroup.alpha = 1f;
            fadeCanvasGroup.blocksRaycasts = true;
        }

        private void Start()
        {
            playerInput.SetMoveAndClickInput(true);

            fadeCanvasGroup.DOFade(0f, fadeDuration).OnComplete(() => fadeCanvasGroup.blocksRaycasts = false);
        }


        private void OnEnable()
        {
            eventChannel.AddListener<ChangeSceneEvent>(OnChangeScene);
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            eventChannel.RemoveListener<ChangeSceneEvent>(OnChangeScene);
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnChangeScene(ChangeSceneEvent evt)
        {
            if (isTransitioning || string.IsNullOrWhiteSpace(evt.SceneName))
                return;

            StartCoroutine(TransitionScene(evt.SceneName));
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            eventChannel.RaiseEvent(MapEvents.SceneLoadedEvent.Init(scene.name));
        }

        private IEnumerator TransitionScene(string sceneName)
        {
            isTransitioning = true;
            fadeCanvasGroup.blocksRaycasts = true;

            yield return fadeCanvasGroup.DOFade(1f, fadeDuration).WaitForCompletion();

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

            if (operation == null)
            {
                fadeCanvasGroup.DOFade(0f, fadeDuration).OnComplete(() => fadeCanvasGroup.blocksRaycasts = false);
                isTransitioning = false;
                yield break;
            }

            yield return operation;

            playerInput.SetMoveAndClickInput(true);

            yield return fadeCanvasGroup.DOFade(0f, fadeDuration).WaitForCompletion();

            fadeCanvasGroup.blocksRaycasts = false;
            isTransitioning = false;
        }
    }
}