using UnityEngine;

namespace StorybookFarm.Client
{
    // Leaves and bark thin out between the camera and the farmer, so the camera need not dodge trees.
    // It used to swing from gap to gap in a wood and spend the time in between inside the leaves.
    public static class SightLine
    {
        public const float Radius = .42f;
        private static readonly int Sight = UnityEngine.Shader.PropertyToID("_StorybookSight");
        private static Shader shader;

        public static Shader Shader => shader != null ? shader : shader = Resources.Load<Shader>("Storybook/SeeThrough");

        public static void Aim(Vector2 farmer) =>
            UnityEngine.Shader.SetGlobalVector(Sight, new Vector4(farmer.x, 1.1f, farmer.y, Radius));

        public static void Off() => UnityEngine.Shader.SetGlobalVector(Sight, Vector4.zero);

        public static bool SeesThrough(Renderer renderer)
        {
            var materials = renderer.sharedMaterials;
            foreach (var material in materials)
                if (material == null || Shader == null || material.shader != Shader) return false;
            return materials.Length > 0;
        }
    }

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
                if (SightLine.SeesThrough(renderer)) continue;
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
                if (!Blocked(subject, camera, true, out var hit)) return camera;
                // Legs inside a stump or a rock hide from every angle, so then the head alone decides.
                if (Search(subject, camera, delta, true, out var pose)) return pose;
                if (!Blocked(subject, camera, false, out _)) return camera;
                if (Search(subject, camera, delta, false, out pose)) return pose;
                var clearDistance = Mathf.Max(0f, hit.distance - .05f);
                return clearDistance >= MinimumFollowDistance ? subject + direction * clearDistance : camera;
            }
            finally { Physics.queriesHitBackfaces = previous; }
        }

        private static bool Search(Vector3 subject, Vector3 camera, Vector3 delta, bool whole, out Vector3 pose)
        {
            var side = Vector3.Cross(Vector3.up, delta).normalized;
            for (var shift = 2f; shift <= 8f; shift += 2f)
                for (var sign = -1; sign <= 1; sign += 2)
                {
                    pose = camera + side * (shift * sign);
                    if (!Blocked(subject, pose, whole, out _)) return true;
                }
            for (var angle = 30f; angle <= 90f; angle += 30f)
                for (var sign = -1; sign <= 1; sign += 2)
                {
                    pose = subject + Quaternion.AngleAxis(angle * sign, Vector3.up) * delta;
                    if (!Blocked(subject, pose, whole, out _)) return true;
                }
            for (var drop = 2f; drop <= 4f; drop += 2f)
                for (var angle = 0f; angle <= 90f; angle += 30f)
                    for (var sign = -1; sign <= 1; sign += 2)
                    {
                        pose = subject + Quaternion.AngleAxis(angle * sign, Vector3.up) * delta
                            - Vector3.up * drop;
                        if (pose.y > subject.y + 1f && !Blocked(subject, pose, whole, out _)) return true;
                    }
            for (var lift = 2f; lift <= 14f; lift += 2f)
            {
                pose = camera + Vector3.up * lift;
                if (!Blocked(subject, pose, whole, out _)) return true;
            }
            pose = camera;
            return false;
        }

        private static bool Blocked(Vector3 subject, Vector3 camera, bool whole, out RaycastHit hit)
        {
            var line = camera - subject;
            if (Physics.SphereCast(subject, Clearance, line.normalized, out hit, line.magnitude,
                1 << Layer, QueryTriggerInteraction.Ignore)) return true;
            if (!whole) return false;
            var lowerBody = subject - Vector3.up * 1.3f;
            line = camera - lowerBody;
            return Physics.Raycast(lowerBody, line.normalized, out hit, line.magnitude,
                1 << Layer, QueryTriggerInteraction.Ignore);
        }
    }
}
