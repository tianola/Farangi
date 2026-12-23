using UnityEngine;

namespace StorybookFarm.Client
{
    public static class CameraObstacles
    {
        public const int Layer = 30;
        public const float Clearance = .25f;
        public const float MinimumFollowDistance = 6f;

        public static void Register(Transform scenery)
        {
            foreach (var filter in scenery.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.gameObject.activeInHierarchy || filter.sharedMesh == null) continue;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || !renderer.enabled) continue;
                var collider = filter.GetComponent<MeshCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                filter.gameObject.layer = Layer;
            }
        }

        public static Vector3 ClearView(Vector3 subject, Vector3 camera)
        {
            var delta = camera - subject;
            var distance = delta.magnitude;
            if (distance < .001f) return camera;
            var direction = delta / distance;
            var previous = Physics.queriesHitBackfaces;
            try
            {
                Physics.queriesHitBackfaces = true;
                if (!Blocked(subject, camera, out var hit)) return camera;
                var side = Vector3.Cross(Vector3.up, direction).normalized;
                for (var shift = 2f; shift <= 8f; shift += 2f)
                    for (var sign = -1; sign <= 1; sign += 2)
                    {
                        var candidate = camera + side * (shift * sign);
                        if (!Blocked(subject, candidate, out _)) return candidate;
                    }
                for (var angle = 30f; angle <= 90f; angle += 30f)
                    for (var sign = -1; sign <= 1; sign += 2)
                    {
                        var candidate = subject + Quaternion.AngleAxis(angle * sign, Vector3.up) * delta;
                        if (!Blocked(subject, candidate, out _)) return candidate;
                    }
                for (var drop = 2f; drop <= 4f; drop += 2f)
                    for (var angle = 0f; angle <= 90f; angle += 30f)
                        for (var sign = -1; sign <= 1; sign += 2)
                        {
                            var candidate = subject + Quaternion.AngleAxis(angle * sign, Vector3.up) * delta
                                - Vector3.up * drop;
                            if (candidate.y > subject.y + 1f && !Blocked(subject, candidate, out _)) return candidate;
                        }
                for (var lift = 2f; lift <= 14f; lift += 2f)
                {
                    var candidate = camera + Vector3.up * lift;
                    if (!Blocked(subject, candidate, out _)) return candidate;
                }
                var clearDistance = Mathf.Max(0f, hit.distance - .05f);
                return clearDistance >= MinimumFollowDistance ? subject + direction * clearDistance : camera;
            }
            finally { Physics.queriesHitBackfaces = previous; }
        }

        private static bool Blocked(Vector3 subject, Vector3 camera, out RaycastHit hit)
        {
            var line = camera - subject;
            if (Physics.SphereCast(subject, Clearance, line.normalized, out hit, line.magnitude,
                1 << Layer, QueryTriggerInteraction.Ignore)) return true;
            var lowerBody = subject - Vector3.up * 1.3f;
            line = camera - lowerBody;
            return Physics.Raycast(lowerBody, line.normalized, out hit, line.magnitude,
                1 << Layer, QueryTriggerInteraction.Ignore);
        }
    }
}
