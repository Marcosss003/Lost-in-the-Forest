using UnityEngine;

namespace Magasa.Forest
{
    // La pose es visual: los scripts de juego siguen controlando el movimiento y el alcance.
    internal sealed class ForestWalkCycle : MonoBehaviour
    {
        private Transform leftHip, rightHip, leftShoulder, rightShoulder;
        private Vector3 previous, rest;
        private bool knight, ready;
        private float phase, blend, measured;
        private float stride, attackLeft, attackDuration, flinch, airBlend, airVertical, runBlend;
        private bool airborne;
        private Transform cape;
        private ForestGoblinMotion importedGoblin;
        internal bool HasImportedGoblin => importedGoblin;
        internal void UseImportedMotion(ForestGoblinMotion model) => importedGoblin = model;
        private float previousHeading, turnOffset, turnBlend, turnPhase;
        private bool hasHeading;
        private float fallTime = -1f;

        internal float AttackProgress => attackDuration <= 0f ? 0f : Mathf.Clamp01(1f - attackLeft / attackDuration);
        internal bool Attacking => attackLeft > 0f;

        internal void Swing()
        {
            attackDuration = knight ? .58f : .52f;
            attackLeft = attackDuration;
        }

        internal void Recoil() { flinch = .27f; attackLeft = 0f; }
        internal void Fall() => fallTime = 0f;

        internal void ResetPose()
        {
            attackLeft = flinch = airBlend = blend = measured = runBlend = 0f;
            turnOffset = turnBlend = turnPhase = phase = 0f;
            airborne = hasHeading = false;
            if (fallTime >= 0f) transform.localRotation = Quaternion.identity;
            fallTime = -1f;
            if (transform.parent) previous = transform.parent.position;
        }

        internal void Bind(bool isKnight)
        {
            knight = isKnight;
            cape = transform.Find("Manto");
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
                           n == "Pierna" || n == "Pezuña" || n == "Resalte de greba" || n == "Vendas";
                bool arm = n == "Brazo bajo armadura" || n == "Brazal" || n == "Guantelete" ||
                           n == "Brazo" || n == "Mano" || n == "Guardabrazo" || n == "Aro del brazo" ||
                           n == "Escudo heráldico" || n == "Espada de entrenamiento" || n == "Garrote del guardián" || n == "Cuchilla del explorador";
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
            if (fallTime >= 0f)
            {
                float before = fallTime;
                fallTime = Mathf.Min(.9f, fallTime + dt);
                if (fallTime > before)
                {
                    if (!importedGoblin || !importedGoblin.PlayFall(fallTime / .9f))
                        transform.localRotation = Quaternion.Euler(0f, 0f, 83f * Mathf.SmoothStep(0f, 1f, fallTime / .9f));
                }
                return;
            }
            if (delta.sqrMagnitude > 7f)
            {
                ResetPose();
                phase = 0f;
                StepPose(0f, dt);
                return;
            }

            float speed = new Vector2(delta.x, delta.z).magnitude / dt;
            // En el aire, las piernas pasan a una pose de salto en lugar de seguir dando pasos.
            airborne = knight && transform.parent.TryGetComponent(out CharacterController body) && !body.isGrounded;
            airVertical = Mathf.Clamp(delta.y / dt, -8f, 6f);
            if (airborne) speed = 0f;
            if (knight) ReadTurn(transform.parent.eulerAngles.y, dt);
            StepPose(speed, dt);
        }

        // La cámara apunta al instante. El cuerpo termina el giro con un paso corto.
        internal void ReadTurn(float heading, float dt)
        {
            float change = hasHeading ? Mathf.DeltaAngle(previousHeading, heading) : 0f;
            previousHeading = heading;
            hasHeading = true;
            turnOffset = Mathf.Clamp(turnOffset - change, -44f, 44f);
            turnOffset = Mathf.MoveTowards(turnOffset, 0f, (Attacking ? 540f : 220f) * dt);
            float effort = Mathf.Clamp01((Mathf.Abs(change) / dt - 18f) / 135f + Mathf.Abs(turnOffset) / 42f);
            turnBlend = Mathf.MoveTowards(turnBlend, effort, (effort > turnBlend ? 10f : 4.5f) * dt);
            turnPhase = turnBlend > .01f ? Mathf.Repeat(turnPhase + 12f * dt, 2f * Mathf.PI) : 0f;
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
            runBlend = Mathf.MoveTowards(runBlend, run, dt * 5f);
            airBlend = Mathf.MoveTowards(airBlend, airborne ? 1f : 0f, dt * 9f);
            transform.localRotation = Quaternion.Euler(runBlend * 10f, 0f, -step * (2f + 2f * runBlend));

            float pivot = turnBlend * (1f - blend) * (1f - airBlend);
            float pivotStep = Mathf.Sin(turnPhase) * pivot;
            leftHip.localRotation *= Quaternion.Euler(13f * pivotStep, -9f * pivot, 0f);
            rightHip.localRotation *= Quaternion.Euler(-13f * pivotStep, 9f * pivot, 0f);
            leftShoulder.localRotation *= Quaternion.Euler(6f * pivotStep, 0f, 0f);
            rightShoulder.localRotation *= Quaternion.Euler(-8f * pivotStep, 0f, 0f);

            if (airBlend > .001f)
            {
                float rise = Mathf.InverseLerp(-5f, 4f, airVertical);
                leftHip.localRotation = Quaternion.Slerp(leftHip.localRotation, Quaternion.Euler(Mathf.Lerp(-17f,-38f,rise),0,0), airBlend);
                rightHip.localRotation = Quaternion.Slerp(rightHip.localRotation, Quaternion.Euler(Mathf.Lerp(13f,25f,rise),0,0), airBlend);
                leftShoulder.localRotation = Quaternion.Slerp(leftShoulder.localRotation, Quaternion.Euler(-34f,0,-12f), airBlend);
                rightShoulder.localRotation = Quaternion.Slerp(rightShoulder.localRotation, Quaternion.Euler(-46f,0,14f), airBlend);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(Mathf.Lerp(-7f,9f,rise),0,0), airBlend);
            }

            float lunge = 0f;
            if (attackLeft > 0f)
            {
                attackLeft = Mathf.Max(0f, attackLeft - dt);
                float t = AttackProgress;
                float wind = t < .34f ? Mathf.SmoothStep(0f,1f,t/.34f) :
                    Mathf.SmoothStep(1f,0f,(t-.34f)/.22f);
                float cut = t < .31f ? 0f : t < .53f ?
                    Mathf.SmoothStep(0f,1f,(t-.31f)/.22f) : Mathf.SmoothStep(1f,0f,(t-.53f)/.47f);
                rightShoulder.localRotation *= Quaternion.Euler(-72f * wind + 68f * cut, -25f * wind - 68f * cut, 26f * wind - 49f * cut);
                leftShoulder.localRotation *= Quaternion.Euler(-22f * wind - 24f * cut, 18f * cut, 10f * cut);
                transform.localRotation *= Quaternion.Euler(-8f * wind + 13f * cut, 22f * wind - 32f * cut, 0f);
                lunge = (knight ? .095f : .19f) * cut;
                bob *= 1f - .55f * cut;
            }
            if (flinch > 0f)
            {
                flinch = Mathf.Max(0f, flinch - dt);
                transform.localRotation *= Quaternion.Euler(-21f * (flinch / .27f),0,7f * (flinch / .27f));
                lunge -= .11f * (flinch / .27f);
            }
            transform.localRotation = Quaternion.Euler(0f, turnOffset, 0f) * transform.localRotation;
            transform.localPosition = rest + new Vector3(.012f * step, bob + .021f * Mathf.Abs(pivotStep), lunge);

            if (importedGoblin)
                importedGoblin.Step(measured, Attacking, AttackProgress, flinch / .27f, dt);

            if (cape)
            {
                float flutter = Mathf.Sin(phase * 2f) * blend;
                cape.localRotation = Quaternion.Euler(
                    4f + 14f * runBlend + 7f * airBlend + 3f * flutter,
                    -turnOffset * .42f, -turnOffset * .18f);
            }
        }
    }
}
