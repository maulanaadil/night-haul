using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>After death the camera follows living teammates or ghosts. Spectators can't touch anything.</summary>
    public sealed class SpectatorCamera : MonoBehaviour
    {
        const float Distance = 3.2f;
        const float Height = 2.1f;

        readonly List<Transform> targets = new List<Transform>();
        GameSession session;
        int index;

        public bool IsActive => enabled;
        public Transform Target => targets.Count > 0 ? targets[Mathf.Clamp(index, 0, targets.Count - 1)] : null;

        public string TargetName
        {
            get
            {
                var t = Target;
                if (t == null)
                {
                    return "the van";
                }
                var agent = t.GetComponent<PlayerAgent>();
                return agent != null ? agent.DisplayName : t.GetComponent<GhostAgent>().DisplayName;
            }
        }

        public void Begin(GameSession owner)
        {
            session = owner;
            transform.SetParent(null, true);
            enabled = true;
            index = 0;
            RefreshTargets();
        }

        public void Next()
        {
            RefreshTargets();
            if (targets.Count > 0)
            {
                index = (index + 1) % targets.Count;
            }
        }

        void RefreshTargets()
        {
            var current = Target;
            targets.Clear();
            foreach (var agent in PlayerAgent.All)
            {
                if (!agent.IsDead && !agent.IsLocal)
                {
                    targets.Add(agent.transform);
                }
            }
            foreach (var ghost in session.Ghosts)
            {
                if (ghost != null)
                {
                    targets.Add(ghost.transform);
                }
            }
            int found = current != null ? targets.IndexOf(current) : -1;
            index = found >= 0 ? found : 0;
        }

        void LateUpdate()
        {
            if (InputHub.Read().NextSpectate)
            {
                Next();
            }
            var target = Target;
            if (target == null || !target.gameObject.activeInHierarchy || IsDeadAgent(target))
            {
                RefreshTargets();
                target = Target;
            }
            Vector3 focus;
            Vector3 desired;
            if (target == null)
            {
                focus = session.Van.transform.position;
                desired = focus + new Vector3(Mathf.Sin(Time.time * 0.2f), 0.6f, Mathf.Cos(Time.time * 0.2f)) * 6f;
            }
            else
            {
                focus = target.position + Vector3.up * 1.3f;
                desired = target.position - target.forward * Distance + Vector3.up * Height;
                if (Physics.Linecast(focus, desired, out var hit, GameLayers.SightBlockers, QueryTriggerInteraction.Ignore))
                {
                    desired = hit.point + (focus - desired).normalized * 0.25f;
                }
            }
            float t = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
            var look = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, t);
        }

        static bool IsDeadAgent(Transform t)
        {
            var agent = t.GetComponent<PlayerAgent>();
            return agent != null && agent.IsDead;
        }
    }
}
