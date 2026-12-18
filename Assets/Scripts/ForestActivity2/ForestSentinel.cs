using UnityEngine;

namespace Magasa.Forest
{
    [DisallowMultipleComponent]
    public sealed class ForestSentinel : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color PatrolColor = new Color(0.42f, 0.17f, 0.12f);
        private static readonly Color AlertColor = new Color(0.92f, 0.23f, 0.12f);
        private Renderer surface;
        private MaterialPropertyBlock color;
        private Vector3 home;
        private Vector3 patrolTarget;
        private Vector3 lastSignal;
        private bool alert;
        private float alertUntil;
        private int waypoint;

        internal void Configure(Renderer mesh)
        {
            surface = mesh;
            color = new MaterialPropertyBlock();
        }

        internal void ResetAt(Vector3 ground)
        {
            home = ground;
            transform.position = ground + Vector3.up;
            waypoint = 0;
            patrolTarget = Waypoint(waypoint);
            transform.rotation = Quaternion.LookRotation(Vector3.right);
            SetAlert(false);
        }

        internal bool Tick(ForestWalker player, float delta)
        {
            Vector3 target = player.transform.position + Vector3.up * 0.85f;
            Vector3 offset = target - transform.position;
            float distance = offset.magnitude;
            bool clear = distance <= 17f && HasLineOfSight(player, target);
            Vector3 flat = ForestSession.Horizontal(offset);
            if (distance < 1.45f && clear) return true;
            bool sees = distance < 13f && clear &&
                        Vector3.Dot(transform.forward, flat.normalized) > 0.38f;
            // Running gives away your position sooner, even outside the visual cone.
            bool hears = player.Running && distance < 15f && Mathf.Abs(offset.y) < 3f;
            if (sees || hears)
            {
                lastSignal = target;
                alertUntil = Time.time + 2.8f;
                SetAlert(true);
            }
            else if (alert && Time.time >= alertUntil) SetAlert(false);

            Vector3 goal = alert ? lastSignal : patrolTarget;
            Vector3 toward = ForestSession.Horizontal(goal - transform.position);
            if (toward.sqrMagnitude < 0.42f)
            {
                if (!alert) patrolTarget = Waypoint(++waypoint);
                return false;
            }

            Vector3 heading = toward.normalized;
            float step = Mathf.Min(toward.magnitude, (alert ? 4.8f : 2.25f) * delta);
            if (!TryStep(heading, step, delta))
            {
                Vector3 side = Quaternion.Euler(0f, 48f, 0f) * heading;
                if (!TryStep(side, step, delta) && !TryStep(Quaternion.Euler(0f, -48f, 0f) * heading, step, delta))
                {
                    if (!alert) patrolTarget = Waypoint(++waypoint);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 320f * delta);
                }
            }
            return false;
        }

        private bool HasLineOfSight(ForestWalker player, Vector3 target)
        {
            if (!Physics.Linecast(transform.position + Vector3.up * 0.45f, target, out RaycastHit hit,
                  Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return hit.transform == player.transform || hit.transform.IsChildOf(player.transform);
        }

        private bool TryStep(Vector3 direction, float distance, float delta)
        {
            if (distance <= 0f) return false;
            Vector3 from = transform.position;
            if (Physics.SphereCast(from + Vector3.up * 0.2f, 0.3f, direction, out _,
                Mathf.Max(0.55f, distance), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            Vector3 next = ForestSession.FindGround(from + direction * distance) + Vector3.up;
            if (Mathf.Abs(next.y - from.y) > 0.6f) return false;
            transform.position = next;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 360f * delta);
            return true;
        }

        private Vector3 Waypoint(int index)
        {
            switch (index % 4)
            {
                case 0: return home + new Vector3(5f, 0f, -2f);
                case 1: return home + new Vector3(2f, 0f, -7f);
                case 2: return home + new Vector3(-5f, 0f, -2f);
                default: return home + new Vector3(-2f, 0f, 5f);
            }
        }

        private void SetAlert(bool active)
        {
            alert = active;
            color.SetColor(BaseColor, active ? AlertColor : PatrolColor);
            surface.SetPropertyBlock(color);
        }
    }
}
