using UnityEngine;

namespace ApexPeaks
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public int cameraMode = 0; // 0 = Side Chase, 1 = Dynamic 3/4, 2 = Low Follow
        public bool showcaseMode = true;
        public float showcaseY = 0f;
        public bool isGarage = false;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (showcaseMode)
            {
                float camX = isGarage ? 2.5f : 0f;
                float dist = isGarage ? 10.5f : 12.0f;
                var desired = new Vector3(camX, showcaseY + 4.0f, -dist);
                transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-5f * dt));
                transform.LookAt(new Vector3(isGarage ? 1.4f : 0f, showcaseY + 1.6f, 0f));
                return;
            }

            if (target == null) return;
            Vector3 p = target.position;
            Vector3 offset;
            Vector3 look;
            if (cameraMode == 0)
            {
                offset = new Vector3(1.5f, 4.8f, -22f);
                look = p + new Vector3(4f, 1.6f, 0f);
            }
            else if (cameraMode == 1)
            {
                offset = new Vector3(-10f, 6.5f, -16f);
                look = p + new Vector3(6f, 1.2f, 0f);
            }
            else
            {
                offset = new Vector3(-5.5f, 2.8f, -8.5f);
                look = p + new Vector3(9f, 1.2f, 0f);
            }

            transform.position = Vector3.Lerp(transform.position, p + offset, 1f - Mathf.Exp(-6.5f * dt));
            transform.LookAt(look);
        }

        public void CycleMode() => cameraMode = (cameraMode + 1) % 3;
    }
}
