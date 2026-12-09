using UnityEngine;
using EvoCreatures.Creature;

namespace EvoCreatures.Environment
{
    // Applies buoyancy + drag to every ArticulationBody part of a creature
    // (torso + active limbs) based on how submerged each one is. This is the
    // component that actually makes deep water behaviorally different from
    // land - without it, water is just a texture the food happens to spawn in.
    [RequireComponent(typeof(CreatureBuilder))]
    public class BuoyancyController : MonoBehaviour
    {
        public WaterVolume Water;

        public float PartRadius = 0.3f; // rough half-thickness of a limb/torso part
        public float BuoyancyCoefficient = 1.15f; // >1 so torso floats rather than hovering neutrally
        public float LinearDragCoefficient = 2.5f;
        public float AngularDragCoefficient = 0.5f;

        [Tooltip("Extra sideways resistance on the torso so it glides forward cleanly.")]
        public float TorsoSideDragMultiplier = 2.5f;

        [Tooltip("Extra resistance on the flat face (local Z) of each fin so wagging creates thrust.")]
        public float FinFaceDragMultiplier = 4.0f;

        private CreatureBuilder _builder;

        private void Awake() => _builder = GetComponent<CreatureBuilder>();

        private void FixedUpdate()
        {
            if (Water == null || _builder == null || _builder.Torso == null) return;

            ApplyToBody(_builder.Torso, isTorso: true);
            foreach (var joint in _builder.ActiveJoints)
                ApplyToBody(joint, isTorso: false);
        }

        private void ApplyToBody(ArticulationBody body, bool isTorso)
        {
            Vector3 pos = body.worldCenterOfMass;
            if (!Water.ContainsXZ(pos)) return;

            float submersion = Water.GetSubmersionFraction(pos.y, PartRadius);
            if (submersion <= 0f) return;

            float gravityMag = Mathf.Abs(Physics.gravity.y);
            Vector3 buoyantForce = Vector3.up * (BuoyancyCoefficient * submersion * body.mass * gravityMag);
            body.AddForce(buoyantForce, ForceMode.Force);

            // Split velocity along local Z (forward on torso, flat paddle normal on fins)
            // so torso glides forward while fins push strongly against water.
            Vector3 axisZ = body.transform.forward;
            Vector3 velAlongZ = axisZ * Vector3.Dot(body.linearVelocity, axisZ);
            Vector3 velPerpZ = body.linearVelocity - velAlongZ;

            float dragZ = isTorso ? LinearDragCoefficient : LinearDragCoefficient * FinFaceDragMultiplier;
            float dragPerp = isTorso ? LinearDragCoefficient * TorsoSideDragMultiplier : LinearDragCoefficient * 0.5f;

            Vector3 dragForce = -(velAlongZ * dragZ + velPerpZ * dragPerp) * submersion;
            body.AddForce(dragForce, ForceMode.Force);

            Vector3 dragTorque = -body.angularVelocity * (AngularDragCoefficient * submersion);
            body.AddTorque(dragTorque, ForceMode.Force);
        }
    }
}
