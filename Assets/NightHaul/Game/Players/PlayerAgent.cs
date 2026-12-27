using System;
using System.Collections.Generic;
using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>A member of the team: the local player or the stand-in teammate. Ghosts hunt these.</summary>
    public sealed class PlayerAgent : MonoBehaviour
    {
        static readonly List<PlayerAgent> all = new List<PlayerAgent>();
        public static IReadOnlyList<PlayerAgent> All => all;

        [SerializeField] int playerId = 1;
        [SerializeField] string displayName = "You";
        [SerializeField] bool isLocal;
        [SerializeField] Transform head;
        [SerializeField] MoverFigure figure;

        public int PlayerId => playerId;
        public string DisplayName => displayName;
        public bool IsLocal => isLocal;
        public Transform Head => head;
        public MoverFigure Figure => figure;
        public Vector3 HeadPosition => head != null ? head.position : transform.position + Vector3.up * 1.5f;

        public bool IsDead { get; private set; }
        public bool IsHidden { get; set; }
        public bool FlashlightOn { get; set; }
        public bool Crouched { get; set; }
        public ItemCarrier Carrier { get; private set; }

        /// <summary>Raised with a velocity when shoved or hit.</summary>
        public event Action<Vector3> Knocked;
        public event Action Died;

        public bool IsTargetable => !IsDead && !IsHidden && isActiveAndEnabled;

        public void Configure(int id, string name, bool local, Transform headTransform, MoverFigure body)
        {
            playerId = id;
            displayName = name;
            isLocal = local;
            head = headTransform;
            figure = body;
        }

        void Awake()
        {
            Carrier = GetComponent<ItemCarrier>();
            // In first person your own body stays out of the way until others need to see it.
            figure.gameObject.SetActive(!isLocal);
        }

        void OnEnable() => all.Add(this);

        void OnDisable() => all.Remove(this);

        public void SetColor(PlayerColor color)
        {
            figure.SetColor(color);
            var hands = GetComponentInChildren<FirstPersonHands>(true);
            if (hands != null)
            {
                hands.SetColor(color);
            }
        }

        public void Knockback(Vector3 velocity)
        {
            if (!IsDead)
            {
                Knocked?.Invoke(velocity);
            }
        }

        /// <summary>Called by the session after the round rules record the death.</summary>
        public void MarkDead()
        {
            if (IsDead)
            {
                return;
            }
            IsDead = true;
            if (Carrier != null)
            {
                Carrier.Drop(Vector3.zero);
            }
            figure.gameObject.SetActive(true);
            figure.LieDown();
            Died?.Invoke();
        }

        public static PlayerAgent Find(int id)
        {
            foreach (var agent in all)
            {
                if (agent.PlayerId == id)
                {
                    return agent;
                }
            }
            return null;
        }
    }
}
