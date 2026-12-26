using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>First-person movement and actions for the local player.</summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerAgent))]
    public sealed class PlayerController : MonoBehaviour
    {
        const float WalkSpeed = 3f;
        const float RunSpeed = 5.2f;
        const float CrouchSpeed = 1.6f;
        const float StandHeight = 1.75f;
        const float CrouchHeight = 1.05f;
        const float StandEye = 1.6f;
        const float CrouchEye = 0.95f;
        const float Gravity = -18f;
        const float RunNoiseInterval = 0.45f;
        const float OtherBodyRadius = 0.3f;

        [SerializeField] Transform head;
        [SerializeField] Camera view;
        [SerializeField] Light flashlight;

        CharacterController controller;
        PlayerAgent agent;
        ItemCarrier carrier;
        Interactor interactor;
        Shover shover;

        float yaw;
        float pitch;
        float verticalSpeed;
        Vector3 knockback;
        float stepTimer;
        float runNoiseTimer;
        HidingSpot hidingIn;
        bool flashlightBeforeHiding;

        public Camera View => view;
        public Transform Head => head;
        public bool IsRunning { get; private set; }
        public HidingSpot HidingIn => hidingIn;
        public float Yaw => yaw;
        public float Pitch => pitch;

        public void Configure(Transform headTransform, Camera camera, Light light)
        {
            head = headTransform;
            view = camera;
            flashlight = light;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            agent = GetComponent<PlayerAgent>();
            carrier = GetComponent<ItemCarrier>();
            interactor = GetComponent<Interactor>();
            shover = GetComponent<Shover>();
            yaw = transform.eulerAngles.y;
            agent.Knocked += v => knockback += v;
            agent.Died += OnDied;
            SetFlashlight(true);
        }

        void Update()
        {
            var session = GameSession.Current;
            if (agent.IsDead || session == null || !session.Round.IsPlaying || session.IsPaused)
            {
                IsRunning = false;
                return;
            }

            var intent = InputHub.Read();
            Look(intent.LookDegrees);

            if (intent.Flashlight && hidingIn == null)
            {
                SetFlashlight(!agent.FlashlightOn);
            }
            if (intent.Context)
            {
                interactor.Perform();
            }
            if (hidingIn != null)
            {
                IsRunning = false;
                return;
            }
            if (intent.Crouch)
            {
                agent.Crouched = !agent.Crouched;
            }
            if (intent.Action)
            {
                if (carrier.HasItem)
                {
                    carrier.Throw();
                }
                else
                {
                    shover.TryShove();
                }
            }
            if (intent.Leave)
            {
                session.RequestExtract(agent);
            }
            Move(intent, session);
        }

        // Teammates move kinematically and on a slow frame can step into us; push out after they move, before the camera renders.
        void LateUpdate()
        {
            if (agent.IsDead || hidingIn != null || !controller.enabled)
            {
                return;
            }
            var push = PushOutOfOthers();
            if (push != Vector3.zero)
            {
                controller.Move(push);
            }
        }

        Vector3 PushOutOfOthers()
        {
            float minDistance = controller.radius + OtherBodyRadius;
            var push = Vector3.zero;
            foreach (var other in PlayerAgent.All)
            {
                if (other == agent || other.IsDead || other.IsHidden)
                {
                    continue;
                }
                var offset = (transform.position - other.transform.position).Flat();
                float distance = offset.magnitude;
                if (distance >= minDistance)
                {
                    continue;
                }
                var away = distance > 0.001f ? offset / distance : -transform.forward;
                push += away * (minDistance - distance);
            }
            return push;
        }

        void Look(Vector2 degrees)
        {
            yaw += degrees.x;
            pitch = Mathf.Clamp(pitch - degrees.y, -80f, 80f);
            if (hidingIn != null)
            {
                pitch = Mathf.Clamp(pitch, -35f, 35f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move(in PlayerIntent intent, GameSession session)
        {
            float magnitude = intent.Move.magnitude;
            bool wantsRun = intent.Run;
            if (wantsRun && agent.Crouched && magnitude > 0.5f)
            {
                agent.Crouched = false;
            }
            IsRunning = wantsRun && magnitude > 0.5f && !agent.Crouched && carrier.CanRun;

            float speed = agent.Crouched ? CrouchSpeed : (IsRunning ? RunSpeed : WalkSpeed);
            speed *= carrier.SpeedMultiplier;
            var input = new Vector3(intent.Move.x, 0f, intent.Move.y);
            var velocity = transform.TransformDirection(input) * speed;

            // Presses down harder the faster you go, so running down the stairs follows the steps instead of hopping.
            verticalSpeed = controller.isGrounded ? -Mathf.Max(2f, speed * magnitude) : verticalSpeed + Gravity * Time.deltaTime;
            velocity.y = verticalSpeed;
            velocity += knockback;
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 20f * Time.deltaTime);
            controller.Move(velocity * Time.deltaTime);

            float targetHeight = agent.Crouched ? CrouchHeight : StandHeight;
            controller.height = Mathf.MoveTowards(controller.height, targetHeight, 4f * Time.deltaTime);
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
            float eye = agent.Crouched ? CrouchEye : StandEye;
            head.localPosition = new Vector3(0f, Mathf.MoveTowards(head.localPosition.y, eye, 3f * Time.deltaTime), 0f);

            Footsteps(magnitude * speed, session);
        }

        void Footsteps(float planarSpeed, GameSession session)
        {
            if (planarSpeed < 0.5f)
            {
                stepTimer = 0f;
                return;
            }
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = IsRunning ? 0.32f : (agent.Crouched ? 0.75f : 0.5f);
                float volume = IsRunning ? 0.7f : (agent.Crouched ? 0.12f : 0.3f);
                SoundBank.PlayAt(SoundBank.Footstep, transform.position, volume, Random.Range(0.9f, 1.1f));
            }
            if (!IsRunning)
            {
                return;
            }
            runNoiseTimer -= Time.deltaTime;
            if (runNoiseTimer <= 0f)
            {
                runNoiseTimer = RunNoiseInterval;
                session.Noise.Emit(transform.position, NoiseRules.Running);
            }
        }

        public void SetFlashlight(bool on)
        {
            agent.FlashlightOn = on;
            if (flashlight != null)
            {
                flashlight.enabled = on;
            }
        }

        public void Teleport(Vector3 position, float yawDegrees, float pitchDegrees = 0f)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            yaw = yawDegrees;
            pitch = pitchDegrees;
            Look(Vector2.zero);
            carrier.SnapHeldToHands();
        }

        public void LookAt(Vector3 worldPoint)
        {
            var dir = worldPoint - head.position;
            float flat = new Vector2(dir.x, dir.z).magnitude;
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(dir.y, flat) * Mathf.Rad2Deg;
            Look(Vector2.zero);
            carrier.SnapHeldToHands();
        }

        public bool EnterHiding(HidingSpot spot)
        {
            if (hidingIn != null || carrier.HasItem || !spot.TryOccupy(agent))
            {
                return false;
            }
            hidingIn = spot;
            agent.IsHidden = true;
            agent.Crouched = false;
            flashlightBeforeHiding = agent.FlashlightOn;
            SetFlashlight(false);
            controller.enabled = false;
            var view = spot.ViewPoint;
            transform.position = view.position - Vector3.up * StandEye;
            head.localPosition = new Vector3(0f, StandEye, 0f);
            yaw = view.eulerAngles.y;
            pitch = 0f;
            Look(Vector2.zero);
            SoundBank.PlayAt(SoundBank.Footstep, transform.position, 0.3f, 0.6f);
            return true;
        }

        public void ExitHiding()
        {
            if (hidingIn == null)
            {
                return;
            }
            var spot = hidingIn;
            hidingIn = null;
            spot.Vacate(agent);
            agent.IsHidden = false;
            var exit = spot.ExitPoint;
            transform.position = exit.position;
            controller.enabled = true;
            yaw = exit.eulerAngles.y;
            Look(Vector2.zero);
            SetFlashlight(flashlightBeforeHiding);
        }

        void OnDied()
        {
            if (hidingIn != null)
            {
                hidingIn.Vacate(agent);
                hidingIn = null;
            }
            agent.IsHidden = false;
            SetFlashlight(false);
            controller.enabled = false;
            IsRunning = false;
        }
    }
}
