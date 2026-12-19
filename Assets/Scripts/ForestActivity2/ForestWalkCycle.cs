using UnityEngine;

namespace Magasa.Forest
{
    // La pose es visual: los scripts de juego siguen controlando el movimiento y el alcance.
    internal sealed class ForestWalkCycle : MonoBehaviour
    {
        private Transform leftHip, rightHip, leftShoulder, rightShoulder;
        private Vector3 previousWorldPosition, restLocalPosition;
        private bool knight, ready;
        private float phase, blend, measuredSpeed;
        private float stride, attackLeft, attackDuration, flinch, airBlend, airVertical, runBlend;
        private bool airborne;
        private Transform cape;
        private float previousHeading, turnOffset, turnBlend, turnPhase;
        private bool hasHeading;
        private float fallTime = -1f;
        private float fallDuration, fallSide;
        private bool useHeavyFall;
        private Vector3 fallOrigin;
        private Quaternion fallStartBodyRotation, fallLeftLeg, fallRightLeg, fallLeftArm, fallRightArm;
        private Renderer[] fallMeshes;
        private Renderer leftFoot, rightFoot;
        private ForestWalker walker;
        private float guardBlend, shieldRecoil;
        private Vector3 leftHipAnchor, rightHipAnchor;

        internal float AttackProgress => attackDuration <= 0f ? 0f : Mathf.Clamp01(1f - attackLeft / attackDuration);
        internal bool Attacking => attackLeft > 0f;

        internal void Swing()
        {
            attackDuration = knight ? .58f : .52f;
            attackLeft = attackDuration;
        }

        internal void CancelSwing() => attackLeft = 0f;
        internal void ShieldImpact() => shieldRecoil = .22f;

        internal void Recoil()
        {
            flinch = .27f;
            attackLeft = 0f;
        }

        internal void Fall(bool heavy)
        {
            fallTime = 0f;
            useHeavyFall = heavy;
            fallDuration = knight ? 1.28f : (heavy ? 1.17f : .91f);
            fallSide = knight || !heavy ? 1f : -1f;
            fallOrigin = transform.localPosition;
            fallStartBodyRotation = transform.localRotation;
            fallLeftLeg = leftHip.localRotation;
            fallRightLeg = rightHip.localRotation;
            fallLeftArm = leftShoulder.localRotation;
            fallRightArm = rightShoulder.localRotation;
            fallMeshes = GetComponentsInChildren<Renderer>();
            attackLeft = flinch = 0f;
        }

        internal void StepFall(float dt)
        {
            if (fallTime < 0f || fallTime >= fallDuration) return;
            fallTime = Mathf.Min(fallDuration, fallTime + Mathf.Max(0f, dt));
            float t = fallTime / fallDuration;

            // El golpe echa el cuerpo hacia atrás; después ceden las rodillas.
            float hit = Mathf.SmoothStep(0f, 1f, t / .14f);
            float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .78f, t));
            float settle = Mathf.InverseLerp(.74f, 1f, t);
            float impact = Mathf.Sin(settle * Mathf.PI) * (1f - settle);
            transform.localRotation = Quaternion.Slerp(fallStartBodyRotation, Quaternion.Euler(
                -16f - 69f * down + 6f * impact, fallSide * 17f * down,
                fallSide * (7f + 17f * down - 8f * impact)), hit);

            leftHip.localRotation = Quaternion.Slerp(fallLeftLeg,
                Quaternion.Euler(-22f + 43f * down - 12f * impact, -13f * down, -12f * down), hit);
            rightHip.localRotation = Quaternion.Slerp(fallRightLeg,
                Quaternion.Euler(-49f + 55f * down + 16f * impact, 10f * down, 17f * down), hit);
            leftShoulder.localRotation = Quaternion.Slerp(fallLeftArm,
                Quaternion.Euler(-65f + 44f * down, -12f * down, -16f - 31f * down + 11f * impact), hit);
            rightShoulder.localRotation = Quaternion.Slerp(fallRightArm,
                Quaternion.Euler(-42f + 55f * down, 19f * down, 22f + 27f * down - 12f * impact), hit);

            if (knight)
            {
                // El escudo abre hacia el suelo al ceder el brazo.
                leftShoulder.localRotation *= Quaternion.Euler(0f, -23f * down, -13f * down);
                if (cape) cape.localRotation = Quaternion.Euler(18f * down, 5f * down, 9f * down);
            }

            float recoil = hit * .14f + down * (useHeavyFall ? .31f : .43f);
            transform.localPosition = fallOrigin + new Vector3(fallSide * down * .16f,
                -.08f * hit - .61f * down + .055f * impact, -recoil);

            // El cuerpo termina apoyado, sin mover el punto de patrulla.
            float lowest = float.PositiveInfinity;
            foreach (Renderer part in fallMeshes)
                if (part && part.enabled) lowest = Mathf.Min(lowest, part.bounds.min.y);
            if (!float.IsPositiveInfinity(lowest))
            {
                Vector3 support = transform.position;
                support.y = transform.parent.position.y - (knight ? 0f : 1f);
                float floor = support.y;
                if (knight)
                {
                    if (Physics.Raycast(support + Vector3.up * .4f, Vector3.down, out RaycastHit ground,
                            8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        floor = ground.point.y;
                }
                else
                {
                    ForestSentinel.TryFloor(support, out floor);
                }
                floor += .015f;
                float correction = floor - lowest;
                float touch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.56f, .80f, t));
                transform.position += Vector3.up * (correction > 0f ? correction : correction * touch);
            }
        }

        internal void ResetPose()
        {
            attackLeft = flinch = airBlend = blend = measuredSpeed = runBlend = 0f;
            turnOffset = turnBlend = turnPhase = phase = 0f;
            guardBlend = shieldRecoil = 0f;
            airborne = hasHeading = false;
            if (fallTime >= 0f)
            {
                transform.localPosition = restLocalPosition;
                transform.localRotation = Quaternion.identity;
                leftHip.localRotation = rightHip.localRotation = Quaternion.identity;
                leftShoulder.localRotation = rightShoulder.localRotation = Quaternion.identity;
                if (cape) cape.localRotation = Quaternion.identity;
                fallMeshes = null;
            }
            fallTime = -1f;
            if (transform.parent) previousWorldPosition = transform.parent.position;
        }

        internal void Bind(bool isKnight)
        {
            // El Animator del prefab sirve también para previsualizar sus clips en el editor.
            // La partida usa las poses adaptadas al movimiento real y al suelo.
            if (transform.parent.TryGetComponent(out Animator preview)) preview.enabled = false;
            knight = isKnight;
            if (knight) walker = transform.parent.GetComponent<ForestWalker>();
            cape = transform.Find("Manto");
            restLocalPosition = transform.localPosition;
            previousWorldPosition = transform.parent.position;
            stride = knight ? 29f : 34f;
            float hipY = knight ? .77f : -.44f;
            float shoulderY = knight ? 1.28f : -.015f;

            // Guardamos las piezas antes de cambiar la jerarquía.
            var modelParts = new Transform[transform.childCount];
            for (int i = 0; i < modelParts.Length; ++i) modelParts[i] = transform.GetChild(i);
            leftHip = Joint("Cadera I", new Vector3(knight ? -.145f : -.135f, hipY, 0));
            rightHip = Joint("Cadera D", new Vector3(knight ? .145f : .135f, hipY, 0));
            leftShoulder = Joint("Hombro I", new Vector3(knight ? -.38f : -.29f, shoulderY, 0));
            rightShoulder = Joint("Hombro D", new Vector3(knight ? .38f : .29f, shoulderY, 0));

            foreach (Transform piece in modelParts)
            {
                string partName = piece.name;
                bool left = piece.localPosition.x < 0f;
                bool leg = partName == "Muslo" || partName == "Rodillera" || partName == "Greba" || partName == "Bota" ||
                           partName == "Pierna" || partName == "Pezuña" || partName == "Resalte de greba" || partName == "Vendas";
                bool arm = partName == "Brazo bajo armadura" || partName == "Brazal" || partName == "Guantelete" ||
                           partName == "Brazo" || partName == "Mano" || partName == "Guardabrazo" || partName == "Aro del brazo" ||
                           partName == "Escudo heráldico" || partName == "Espada de entrenamiento" || partName == "Garrote del guardián" || partName == "Cuchilla del explorador";
                if (leg) piece.SetParent(left ? leftHip : rightHip, true);
                else if (arm) piece.SetParent(left ? leftShoulder : rightShoulder, true);
            }
            leftHipAnchor = leftHip.localPosition;
            rightHipAnchor = rightHip.localPosition;
            if (!knight)
            {
                leftFoot = leftHip.Find("Pezuña")?.GetComponent<Renderer>();
                rightFoot = rightHip.Find("Pezuña")?.GetComponent<Renderer>();
            }
            ready = true;
        }

        private Transform Joint(string label, Vector3 anchor)
        {
            Transform existing = transform.Find(label);
            if (existing) return existing;
            var t = new GameObject(label).transform;
            t.SetParent(transform, false);
            t.localPosition = anchor;
            return t;
        }

        private void LateUpdate()
        {
            if (!ready || !transform.parent) return;
            Vector3 position = transform.parent.position;
            Vector3 delta = position - previousWorldPosition;
            previousWorldPosition = position;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (fallTime >= 0f)
            {
                StepFall(dt);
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
            if (!walker) return;
            RaiseShield(dt);
            if (walker.Dodging) PoseDodge(walker.DodgeProgress, walker.DodgeSide, walker.DodgeForward);
        }

        private void RaiseShield(float dt)
        {
            guardBlend = Mathf.MoveTowards(guardBlend, walker.Defending ? 1f : 0f, dt * 9f);
            shieldRecoil = Mathf.Max(0f, shieldRecoil - dt);
            PoseShield(guardBlend, shieldRecoil);
        }

        private void PoseShield(float blend, float recoil)
        {
            if (blend < .001f) return;

            float weight = Mathf.SmoothStep(0f, 1f, blend);
            float impact = Mathf.Sin(recoil / .22f * Mathf.PI) * weight;
            leftShoulder.localRotation = Quaternion.Slerp(leftShoulder.localRotation,
                Quaternion.Euler(-71f + 18f * impact, -14f, 28f), weight);
            rightShoulder.localRotation = Quaternion.Slerp(rightShoulder.localRotation,
                Quaternion.Euler(12f, -23f, 17f), weight);
            transform.localRotation *= Quaternion.Euler(7f * weight - 11f * impact, -10f * weight, 0f);
            transform.localPosition += new Vector3(0f, -.07f * weight, -.10f * impact);
        }

        private void PoseDodge(float t, float side, float forward)
        {
            float weight = Mathf.SmoothStep(0f, 1f, t / .22f) *
                Mathf.SmoothStep(1f, 0f, (t - .48f) / .52f);

            transform.localPosition += new Vector3(.10f * side, -.26f, .07f * forward) * weight;
            transform.localRotation *= Quaternion.Euler(17f * forward * weight, 0f, -23f * side * weight);
            leftHip.localRotation = Quaternion.Slerp(leftHip.localRotation,
                Quaternion.Euler(-42f, -9f, -13f - 18f * side), weight);
            rightHip.localRotation = Quaternion.Slerp(rightHip.localRotation,
                Quaternion.Euler(30f, 9f, 13f - 18f * side), weight);
            leftShoulder.localRotation = Quaternion.Slerp(leftShoulder.localRotation, Quaternion.Euler(-55f, -12f, -8f), weight);
            rightShoulder.localRotation = Quaternion.Slerp(rightShoulder.localRotation, Quaternion.Euler(-27f, 15f, 28f), weight);
            if (cape) cape.localRotation *= Quaternion.Euler(24f * weight, -22f * side * weight, 0f);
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
            measuredSpeed = Mathf.MoveTowards(measuredSpeed, speed, dt * 13f);
            blend = Mathf.MoveTowards(blend, Mathf.Clamp01((measuredSpeed - .12f) / 1.1f), dt * 7f);
            float run = Mathf.InverseLerp(2.2f, 6.1f, measuredSpeed);
            float rate = Mathf.Lerp(.95f, 2.22f, Mathf.InverseLerp(.2f, 6.1f, measuredSpeed));
            if (blend > .001f) phase = Mathf.Repeat(phase + dt * Mathf.PI * 2f * rate, Mathf.PI * 2f);
            float step = Mathf.Sin(phase) * blend;
            leftHip.localPosition = leftHipAnchor;
            rightHip.localPosition = rightHipAnchor;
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
            transform.localPosition = restLocalPosition + new Vector3(.012f * step, bob + .021f * Mathf.Abs(pivotStep), lunge);

            if (!knight)
            {
                PlantFoot(leftHip, leftFoot, Mathf.Max(0f, -step));
                PlantFoot(rightHip, rightFoot, Mathf.Max(0f, step));
            }

            if (cape)
            {
                float flutter = Mathf.Sin(phase * 2f) * blend;
                cape.localRotation = Quaternion.Euler(
                    4f + 14f * runBlend + 7f * airBlend + 3f * flutter,
                    -turnOffset * .42f, -turnOffset * .18f);
            }
        }
        // El pie que apoya sigue la altura del terreno mientras el otro avanza.
        private void PlantFoot(Transform hip, Renderer foot, float lifting)
        {
            if (!foot) return;
            Vector3 footPoint = foot.bounds.center;
            footPoint.y = transform.parent.position.y - 1f;
            if (!ForestSentinel.TryFloor(footPoint, out float floor)) return;
            float target = floor + .018f + .135f * lifting;
            float adjust = Mathf.Clamp(target - foot.bounds.min.y, -.40f, .40f);
            hip.position += Vector3.up * adjust;
        }

    }
}
