using UnityEngine;

namespace Magasa.Forest
{
    // Preview only: visual locomotion does not change hit detection or movement.
    internal sealed class ForestWalkCycle : MonoBehaviour
    {
        private Transform leftHip, rightHip, leftShoulder, rightShoulder;
        private Vector3 previous, rest;
        private bool knight, ready;
        private float phase, blend, measured;
        private float stride;

        internal void Bind(bool isKnight)
        {
            knight = isKnight;
            rest = transform.localPosition;
            previous = transform.parent.position;
            stride = knight ? 29f : 34f;
            float hipY = knight ? .77f : -.44f;
            float shoulderY = knight ? 1.28f : -.015f;

            var source = new Transform[transform.childCount];
            for (int i = 0; i < source.Length; ++i) source[i] = transform.GetChild(i);
            leftHip = Joint("Cadera I", new Vector3(knight ? -.145f : -.135f, hipY, 0));
            rightHip = Joint("Cadera D", new Vector3(knight ? .145f : .135f, hipY, 0));
            leftShoulder = Joint("Hombro I", new Vector3(knight ? -.38f : -.29f, shoulderY, 0));
            rightShoulder = Joint("Hombro D", new Vector3(knight ? .38f : .29f, shoulderY, 0));

            foreach (Transform piece in source)
            {
                string n = piece.name;
                bool left = piece.localPosition.x < 0f;
                bool leg = n == "Muslo" || n == "Rodillera" || n == "Greba" || n == "Bota" ||
                           n == "Pierna" || n == "Pezuña";
                bool arm = n == "Brazo bajo armadura" || n == "Brazal" || n == "Guantelete" ||
                           n == "Brazo" || n == "Mano" || n == "Guardabrazo" ||
                           n == "Escudo heráldico" || n == "Espada de entrenamiento";
                if (leg) piece.SetParent(left ? leftHip : rightHip, true);
                else if (arm) piece.SetParent(left ? leftShoulder : rightShoulder, true);
            }
            ready = true;
        }

        private Transform Joint(string label, Vector3 anchor)
        {
            var t = new GameObject(label).transform;
            t.SetParent(transform, false);
            t.localPosition = anchor;
            return t;
        }

        private void LateUpdate()
        {
            if (!ready || !transform.parent) return;
            Vector3 position = transform.parent.position;
            Vector3 delta = position - previous;
            previous = position;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (delta.sqrMagnitude > 7f)
            {
                blend = measured = 0f;
                phase = 0f;
                StepPose(0f, dt);
                return;
            }

            float speed = new Vector2(delta.x, delta.z).magnitude / dt;
            // Do not cycle the feet while the knight is airborne.
            if (knight && transform.parent.TryGetComponent(out CharacterController body) && !body.isGrounded)
                speed = 0f;
            StepPose(speed, dt);
        }

        internal void StepPose(float speed, float dt)
        {
            measured = Mathf.MoveTowards(measured, speed, dt * 13f);
            blend = Mathf.MoveTowards(blend, Mathf.Clamp01((measured - .12f) / 1.1f), dt * 7f);
            float run = Mathf.InverseLerp(2.2f, 6.1f, measured);
            float rate = Mathf.Lerp(.95f, 2.22f, Mathf.InverseLerp(.2f, 6.1f, measured));
            if (blend > .001f) phase = Mathf.Repeat(phase + dt * Mathf.PI * 2f * rate, Mathf.PI * 2f);
            float step = Mathf.Sin(phase) * blend;
            float arm = Mathf.Sin(phase - .10f) * blend;
            float hip = stride + 9f * run;
            leftHip.localRotation = Quaternion.Euler(hip * step, 0f, 0f);
            rightHip.localRotation = Quaternion.Euler(-hip * step, 0f, 0f);
            leftShoulder.localRotation = Quaternion.Euler(-(knight ? 18f : 26f) * arm, 0f, 0f);
            rightShoulder.localRotation = Quaternion.Euler((knight ? 22f : 26f) * arm, 0f, 0f);
            float bob = (.022f + .022f * run) * (1f - Mathf.Cos(phase * 2f)) * .5f * blend;
            transform.localPosition = rest + new Vector3(.012f * step, bob, 0f);
        }
    }
}
