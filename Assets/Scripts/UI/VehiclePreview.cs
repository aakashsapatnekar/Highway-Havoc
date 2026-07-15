using HighwayHavoc.Vehicles;
using UnityEngine;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// Rotating 3D vehicle preview for the Garage. Spawns the model at a world
    /// anchor visible to the menu camera and slowly turns it.
    /// Instantiate/Destroy is fine HERE: pooling is a gameplay-loop rule; a
    /// menu builds one model per browse click.
    /// </summary>
    public class VehiclePreview : MonoBehaviour
    {
        [Tooltip("Where the preview model appears (world space, seen by the menu camera).")]
        [SerializeField] private Vector3 previewPosition = new Vector3(0f, -0.8f, -5.2f);

        [Tooltip("Turntable speed, degrees/second.")]
        [SerializeField] private float rotationSpeed = 35f;

        private GameObject _current;

        public void Show(VehicleData data)
        {
            Clear();
            if (data == null) return;

            _current = new GameObject("GaragePreview");
            _current.transform.position = previewPosition;
            _current.transform.rotation = Quaternion.Euler(0f, 150f, 0f); // 3/4 view start
            VehicleModelFactory.CreateModel(data, _current.transform);
        }

        public void Clear()
        {
            if (_current != null) Destroy(_current);
        }

        private void Update()
        {
            if (_current != null)
                _current.transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
