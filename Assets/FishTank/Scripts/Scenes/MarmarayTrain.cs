using System.Collections.Generic;
using UnityEngine;

namespace FishTank
{
    /// <summary>A train that follows its track, stops at the station and starts again from the other end.</summary>
    public class MarmarayTrain : MonoBehaviour
    {
        public float maxSpeedMps = 33f;
        public float accelerationMps2 = 2.5f;
        public float stationWaitSec = 6f;

        readonly List<Transform> _cars = new List<Transform>();
        List<Vector2> _track;
        float[] _distance; // along the track, at each point
        float _scale, _z, _carPitch, _station, _head, _speed, _wait;

        float Length => _cars.Count * _carPitch;

        /// <param name="track">Track in metres, in the driving direction.</param>
        public void Init(List<Vector2> track, List<Transform> cars, float carPitchM, float metersToMm, float z, float stationX, float startX)
        {
            _track = track; _scale = metersToMm; _z = z; _carPitch = carPitchM;
            _cars.AddRange(cars);
            _distance = new float[track.Count];
            for (int i = 1; i < track.Count; i++) _distance[i] = _distance[i - 1] + Vector2.Distance(track[i - 1], track[i]);
            _station = DistanceAtX(stationX) + Length / 2f; // the middle of the train stops at the station
            _head = DistanceAtX(startX);
            _speed = maxSpeedMps;
            PlaceCars();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_wait > 0f) { _wait -= dt; return; }

            float target = maxSpeedMps, toStation = _station - _head;
            // v^2 = 2 a d gives the highest speed that can still stop in time.
            if (toStation > 0f) target = Mathf.Min(target, Mathf.Sqrt(2f * accelerationMps2 * toStation) + 0.3f);
            _speed = target < _speed ? target : Mathf.Min(target, _speed + accelerationMps2 * dt);
            _head += _speed * dt;
            if (toStation > 0f && _head >= _station) { _head = _station + 1e-3f; _speed = 0f; _wait = stationWaitSec; }
            if (_head - Length > _distance[_distance.Length - 1]) _head = 0f;
            PlaceCars();
        }

        void PlaceCars()
        {
            for (int i = 0; i < _cars.Count; i++)
            {
                float center = _head - (i + 0.5f) * _carPitch;
                bool onTrack = center > _carPitch && center < _distance[_distance.Length - 1] - _carPitch;
                if (_cars[i].gameObject.activeSelf != onTrack) _cars[i].gameObject.SetActive(onTrack);
                if (!onTrack) continue;
                Vector2 a = PointAt(center - _carPitch * 0.35f), b = PointAt(center + _carPitch * 0.35f), p = (a + b) / 2f, d = b - a;
                _cars[i].localPosition = new Vector3(p.x * _scale, p.y * _scale, _z);
                _cars[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            }
        }

        Vector2 PointAt(float d)
        {
            int i = 1;
            while (i < _distance.Length - 1 && _distance[i] < d) i++;
            return Vector2.LerpUnclamped(_track[i - 1], _track[i], (d - _distance[i - 1]) / (_distance[i] - _distance[i - 1]));
        }

        float DistanceAtX(float x)
        {
            for (int i = 1; i < _track.Count; i++)
            {
                float a = _track[i - 1].x, b = _track[i].x;
                if ((x - a) * (x - b) <= 0f && a != b) return Mathf.Lerp(_distance[i - 1], _distance[i], (x - a) / (b - a));
            }
            return 0f;
        }
    }
}
