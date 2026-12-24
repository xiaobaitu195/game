using UnityEngine;

namespace Qingming
{
    internal sealed class FarMountainFollow : MonoBehaviour
    {
        private Transform targetCamera;
        private Transform[] layers;
        private Vector3[] offsets;

        internal void Initialize(Transform cameraTransform, Transform[] mountainLayers)
        {
            targetCamera = cameraTransform;
            layers = mountainLayers;
            offsets = new Vector3[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                offsets[i] = layers[i].position - targetCamera.position;
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null || layers == null)
            {
                return;
            }

            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].position = targetCamera.position + offsets[i];
            }
        }
    }
}
