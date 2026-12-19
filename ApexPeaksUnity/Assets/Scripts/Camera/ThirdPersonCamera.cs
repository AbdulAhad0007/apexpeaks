using UnityEngine;

namespace ApexPeaks
{
    public enum CamViewMode { RearFollow, CloseFollow, FarFollow, Cinematic }

    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform vehicleTarget;
        public Transform characterTarget;
        public bool isDriving = true;
        public bool showcaseMode = true;
        public bool isGarage = false;
        public float showcaseY = 0f;

        public CamViewMode viewMode = CamViewMode.RearFollow;
        public float sensitivity = 1.0f;
        public float distanceScale = 1.0f;

        private float orbitYaw = 0f;
        private float orbitPitch = 16f;
        private float cinAngle = 0f;

        public void CycleMode()
        {
            viewMode = (CamViewMode)(((int)viewMode + 1) % 4);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            if (showcaseMode)
            {
                float camX = isGarage ? 2.6f : 0f;
                float dist = (isGarage ? 9.5f : 11.2f) * distanceScale;
                Vector3 desired = new Vector3(camX, showcaseY + 3.2f, -dist);
                transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-5f * dt));
                transform.LookAt(new Vector3(isGarage ? 1.2f : 0f, showcaseY + 1.4f, 0f));
                return;
            }

            if (isDriving)
            {
                if (vehicleTarget == null) return;
                FollowVehicleRear(dt);
            }
            else
            {
                if (characterTarget == null) return;
                FollowCharacter(dt);
            }
        }

        private void FollowVehicleRear(float dt)
        {
            Vector3 targetPos = vehicleTarget.position;
            Vector3 forward = vehicleTarget.forward;

            float dist = 8.5f * distanceScale;
            float height = 3.4f;
            float lookAhead = 4.0f;

            switch (viewMode)
            {
                case CamViewMode.CloseFollow:
                    dist = 6.2f * distanceScale;
                    height = 2.6f;
                    lookAhead = 5.0f;
                    break;
                case CamViewMode.FarFollow:
                    dist = 12.2f * distanceScale;
                    height = 4.8f;
                    lookAhead = 3.5f;
                    break;
                case CamViewMode.Cinematic:
                    cinAngle += 18f * dt;
                    Vector3 cinOffset = Quaternion.Euler(0f, cinAngle, 0f) * Vector3.back * (10.5f * distanceScale);
                    Vector3 cinPos = targetPos + cinOffset + Vector3.up * 3.8f;
                    transform.position = Vector3.Lerp(transform.position, cinPos, 1f - Mathf.Exp(-3.5f * dt));
                    transform.LookAt(targetPos + Vector3.up * 1.3f);
                    return;
            }

            // Position directly behind the vehicle's rear
            Vector3 desiredPos = targetPos - forward * dist + Vector3.up * height;
            if (GameManager.Instance != null && GameManager.Instance.CurrentWorld != null)
            {
                float terrainMinY = GameManager.Instance.CurrentWorld.GetHeight(desiredPos.x, desiredPos.z) + 1.2f;
                if (desiredPos.y < terrainMinY) desiredPos.y = terrainMinY;
            }
            Vector3 lookAtPos = targetPos + forward * lookAhead + Vector3.up * 1.35f;

            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-8.5f * dt));
            Quaternion desiredRot = Quaternion.LookRotation(lookAtPos - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-10f * dt));
        }

        private void FollowCharacter(float dt)
        {
            if (Input.GetMouseButton(1))
            {
                orbitYaw += Input.GetAxis("Mouse X") * 3.2f * sensitivity;
                orbitPitch = Mathf.Clamp(orbitPitch - Input.GetAxis("Mouse Y") * 2.2f * sensitivity, 5f, 45f);
            }

            float dist = 5.2f * distanceScale;
            Quaternion rot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
            Vector3 desiredPos = characterTarget.position + Vector3.up * 1.6f + rot * (Vector3.back * dist);
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-10f * dt));
            transform.LookAt(characterTarget.position + Vector3.up * 1.5f);
        }
    }
}
