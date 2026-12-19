using UnityEngine;

namespace Magasa.Forest
{
    [DisallowMultipleComponent]
    public sealed class ForestSentinel : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float ChaseRadius = 24f;
        private const float AlertMemorySeconds = 3.5f;
        private const float FloorClearance = 1f;
        private const float MaxStepHeight = .40f;
        private static readonly Color ScoutTunic = new Color(.26f, .19f, .35f);
        private static readonly Color GuardianTunic = new Color(.25f, .15f, .10f);
        private static readonly Color AlertColor = new Color(.92f, .23f, .12f);
        private static readonly Color HitColor = new Color(.78f, .69f, .18f);

        private Color patrolColor;
        [SerializeField] private Renderer surface;
        private MaterialPropertyBlock color;
        private Vector3 home;
        private Vector3 patrolTarget;
        private Vector3 lastKnownPlayerPosition;
        private bool alert;
        private float alertUntil, staggerUntil, attackLandsAt, nextAttackAllowedAt;
        private ForestWalkCycle pose;
        [SerializeField] private bool scout;
        private bool staggered;
        private int waypoint;
        private int health;
        internal bool Defeated => health == 0;
        private float ChaseSpeed => scout ? 5.2f : 4.6f;
        private float PatrolSpeed => scout ? 2.6f : 2.0f;

        internal void Configure()
        {
            pose = GetComponentInChildren<ForestWalkCycle>();
            pose.Bind(false);
            patrolColor = scout ? ScoutTunic : GuardianTunic;
            color = new MaterialPropertyBlock();
        }

        internal void ResetAt(Vector3 ground)
        {
            home = ground;
            health = scout ? 2 : 3;
            staggered = false;
            staggerUntil = 0f;
            attackLandsAt = nextAttackAllowedAt = 0f;
            if (pose) pose.ResetPose();
            transform.position = ground + Vector3.up * FloorClearance;
            waypoint = 0;
            patrolTarget = GetPatrolWaypoint(waypoint);
            transform.rotation = Quaternion.LookRotation(Vector3.right);
            SetAlert(false);
        }

        internal bool Tick(ForestWalker player, float delta)
        {
            if (Defeated) return false;
            if (staggered)
            {
                if (Time.time < staggerUntil) return false;
                staggered = false;
                SetAlert(false);
            }
            Vector3 target = player.transform.position + Vector3.up * 0.85f;
            Vector3 offset = target - transform.position;
            float distance = offset.magnitude;
            bool targetIsVisible = distance <= 17f && HasLineOfSight(player, target);
            Vector3 flat = ForestSession.Horizontal(offset);
            // Durante la preparación del golpe, el jugador aún puede esquivar o aturdir.
            if (attackLandsAt > 0f)
            {
                if (flat.sqrMagnitude > .025f) transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(flat), 560f * delta);
                if (Time.time < attackLandsAt) return false;
                attackLandsAt = 0f;
                if (targetIsVisible && distance < (scout ? 1.75f : 2.05f)) return true;
            }
            if (targetIsVisible && distance < 1.9f && Time.time >= nextAttackAllowedAt)
            {
                attackLandsAt = Time.time + (scout ? .29f : .45f);
                nextAttackAllowedAt = Time.time + (scout ? .79f : 1.05f);
                if (pose) pose.Swing();
                return false;
            }
            bool seesPlayer = distance < (scout ? 12f : 15f) && targetIsVisible &&
                        (distance < 6.5f || Vector3.Dot(transform.forward, flat.normalized) > .20f);
            // Un esprint delata al jugador aunque esté fuera del campo de visión.
            bool hearsPlayer = player.Running && distance < (scout ? 16f : 10f) && Mathf.Abs(offset.y) < 3f;
            // Cada goblin vuelve a su zona si la persecución se alarga demasiado.
            bool withinChaseRadius = ForestSession.Horizontal(transform.position - home).sqrMagnitude < ChaseRadius * ChaseRadius;
            if ((seesPlayer || hearsPlayer) && withinChaseRadius)
            {
                lastKnownPlayerPosition = target;
                alertUntil = Time.time + AlertMemorySeconds;
                SetAlert(true);
            }
            else if (alert && (!withinChaseRadius || Time.time >= alertUntil)) SetAlert(false);

            Vector3 goal = alert ? lastKnownPlayerPosition : patrolTarget;
            Vector3 toward = ForestSession.Horizontal(goal - transform.position);
            if (toward.sqrMagnitude < 0.42f)
            {
                if (!alert) patrolTarget = GetPatrolWaypoint(++waypoint);
                return false;
            }

            Vector3 heading = toward.normalized;
            float speed = alert ? ChaseSpeed : PatrolSpeed;
            float step = Mathf.Min(toward.magnitude, speed * delta);
            if (!TryStep(heading, step, delta))
            {
                Vector3 side = Quaternion.Euler(0f, 48f, 0f) * heading;
                if (!TryStep(side, step, delta) && !TryStep(Quaternion.Euler(0f, -48f, 0f) * heading, step, delta))
                {
                    if (!alert) patrolTarget = GetPatrolWaypoint(++waypoint);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 320f * delta);
                }
            }
            return false;
        }

        internal bool CanBeHit(ForestWalker player, out float distance)
        {
            Vector3 offset = transform.position - (player.transform.position + Vector3.up * .9f);
            distance = offset.magnitude;
            return !Defeated && distance < 2.60f &&
                   Vector3.Dot(player.transform.forward, ForestSession.Horizontal(offset).normalized) > .40f &&
                   HasLineOfSight(player, player.transform.position + Vector3.up * .9f);
        }

        internal void TakeHit()
        {
            if (Defeated) return;
            health--;
            if (Defeated)
            {
                attackLandsAt = 0f;
                staggered = false;
                SetAlert(false);
                if (pose) pose.Fall(!scout);
                return;
            }
            Stagger();
        }

        private void Stagger()
        {
            staggered = true;
            attackLandsAt = 0f;
            if (pose) pose.Recoil();
            staggerUntil = Time.time + .95f;
            SetAlert(false);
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
            Vector3 next = from + direction * distance;
            next.y = from.y - FloorClearance;
            if (!TryFloor(next, out float floor)) return false;
            if (Mathf.Abs(floor - next.y) > MaxStepHeight) return false;
            next.y = floor + FloorClearance;
            transform.position = next;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 360f * delta);
            return true;
        }

        internal static bool TryFloor(Vector3 aroundFeet, out float floor)
        {
            if (Physics.Raycast(aroundFeet + Vector3.up * .62f, Vector3.down,
                    out RaycastHit hit, 1.18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.normal.y >= .64f)
            {
                floor = hit.point.y;
                return true;
            }
            floor = aroundFeet.y;
            return false;
        }

        private Vector3 GetPatrolWaypoint(int index)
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
            Color tint = staggered ? HitColor : active ? AlertColor : patrolColor;
            color.SetColor(BaseColor, tint);
            color.SetColor("_Color", tint);
            surface.SetPropertyBlock(color);
        }
    }
}
