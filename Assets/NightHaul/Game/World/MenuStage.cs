using NightHaul.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightHaul.Game
{
    /// <summary>What you see behind the main menu: the real house at night, and one of them waiting in the doorway.</summary>
    public sealed class MenuStage : MonoBehaviour
    {
        const float SecondsPerGhost = 14f;

        // The doorway sits on the right of the picture, and the porch posts stay clear of the logo.
        static readonly Vector3 CameraPlace = new Vector3(-1.05f, 1.35f, -3.5f);
        static readonly Vector3 CameraTarget = new Vector3(-1.58f, 1.3f, 0.3f);
        static readonly Vector3 Doorway = new Vector3(0.05f, 0f, 0.5f);

        GameSession session;
        GhostAgent ghost;
        GhostFigure figure;
        Light hallGlow;
        VolumeProfile mood;
        float shownFor;
        bool wasHeard;

        public Camera View { get; private set; }

        public static MenuStage Create(GameSession session, GameObject ghostPrefab)
        {
            var stage = new GameObject("Menu Stage").AddComponent<MenuStage>();
            stage.session = session;
            stage.Build(ghostPrefab);
            return stage;
        }

        void Build(GameObject ghostPrefab)
        {
            var playerView = session.LocalController.View;
            playerView.enabled = false;
            session.LocalController.SetFlashlight(false);

            View = new GameObject("Menu Camera").AddComponent<Camera>();
            View.transform.SetParent(transform, false);
            View.CopyFrom(playerView);
            View.cullingMask &= ~(1 << GameLayers.FirstPerson);
            View.fieldOfView = 42f;
            var look = View.gameObject.AddComponent<UniversalAdditionalCameraData>();
            look.renderPostProcessing = true;
            look.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            // She only poses here: no senses, no path finding, and she is not one of the round's ghosts.
            var body = Instantiate(ghostPrefab, Doorway, Quaternion.Euler(0f, 186f, 0f), transform);
            body.GetComponent<NavMeshAgent>().enabled = false;
            ghost = body.GetComponent<GhostAgent>();
            ghost.enabled = false;
            figure = body.GetComponentInChildren<GhostFigure>();
            ghost.Wear(GhostKind.Putih);

            hallGlow = new GameObject("Hall Glow").AddComponent<Light>();
            hallGlow.transform.SetParent(transform, false);
            hallGlow.transform.position = new Vector3(0f, 1.9f, 2.2f);
            hallGlow.type = LightType.Point;
            hallGlow.range = 6f;
            hallGlow.color = new Color(1f, 0.6f, 0.32f);
            hallGlow.shadows = LightShadows.None;

            // Darker than the game itself, so the doorway is the only thing that glows.
            mood = ScriptableObject.CreateInstance<VolumeProfile>();
            var grade = mood.Add<ColorAdjustments>();
            grade.postExposure.Override(-0.55f);
            grade.contrast.Override(16f);
            var volume = gameObject.AddComponent<Volume>();
            volume.priority = 2f;
            volume.sharedProfile = mood;
            Frame(0f);
        }

        void OnDestroy() => Destroy(mood);

        void Update()
        {
            float time = Time.time;
            Frame(time);
            figure.LookAt(View.transform.position);
            figure.Animate(GhostState.Patrol, Time.deltaTime);
            shownFor += Time.deltaTime;
            if (shownFor > 3f && !wasHeard)
            {
                wasHeard = true;
                SoundBank.Play2D(session.Audio.MenuLaugh, 0.35f);
            }
            if (shownFor >= SecondsPerGhost)
            {
                shownFor = 0f;
                ghost.Wear(GhostKinds.ForArrival((int)ghost.Kind + 1));
            }
        }

        void Frame(float time)
        {
            var drift = new Vector3(Mathf.Sin(time * 0.21f) * 0.12f, Mathf.Sin(time * 0.33f) * 0.04f, 0f);
            View.transform.position = CameraPlace + drift;
            View.transform.LookAt(CameraTarget);

            // The light behind her fails for a moment just before the next one takes her place.
            float failing = Mathf.InverseLerp(SecondsPerGhost - 0.5f, SecondsPerGhost - 0.1f, shownFor);
            float returning = Mathf.InverseLerp(0f, 0.6f, shownFor);
            float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(time * 6f, 0.5f);
            hallGlow.intensity = 11f * flicker * (1f - failing) * returning;
        }

        /// <summary>Hands the picture back to the player.</summary>
        public void Close()
        {
            session.LocalController.View.enabled = true;
            session.LocalController.SetFlashlight(true);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
