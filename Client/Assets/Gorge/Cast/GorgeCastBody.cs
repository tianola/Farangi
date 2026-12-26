using UnityEngine;
using N = System.Numerics;

namespace StorybookFarm.Gorge
{
    /// <summary>A figure from Art/Cast on the screen: one skinned mesh, posed every frame from what the rules say it is doing.</summary>
    public sealed class GorgeCastBody : MonoBehaviour, IGorgeFoeBody
    {
        private CastRig _rig; private CastPose _pose; private Transform[] _bones; private Vector3 _was; private float _walked, _speed, _clock, _since; private string _act; private GathererStance _from, _now;

        private static Vector3 V(N.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>The painted material of a plain figure. Its first part can be a bulb, which only glows and takes no paint.</summary>
        public static Material Cloth(GameObject plain)
        {
            foreach (var r in plain.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m.shader.name == "Rim/Solid") return m;
            return null;
        }

        /// <param name="like">A material of the gorge whose shader and textures the figure borrows.</param>
        public static GorgeCastBody Make(string name, Material like)
        {
            var file = Resources.Load<TextAsset>("Cast/" + name); if (file == null || like == null) return null;
            CastFig fig; using (var s = new System.IO.MemoryStream(file.bytes)) fig = CastFig.Read(s);
            var body = new GameObject(name).AddComponent<GorgeCastBody>(); body.Build(fig, like); return body;
        }

        private void Build(CastFig fig, Material like)
        {
            _rig = fig.Rig; _pose = new CastPose(_rig); _bones = new Transform[_rig.Count]; var binds = new Matrix4x4[_rig.Count];
            for (var i = 0; i < _rig.Count; i++)
            {
                var p = _rig.Parents[i]; var t = _bones[i] = new GameObject(_rig.Names[i]).transform;
                t.SetParent(p < 0 ? transform : _bones[p], false); t.localPosition = V(p < 0 ? _rig.Heads[i] : _rig.Heads[i] - _rig.Heads[p]); binds[i] = Matrix4x4.Translate(-V(_rig.Heads[i]));
            }
            var points = 0; foreach (var s in fig.Skins) points += s.Places.Length / 3;
            var places = new Vector3[points]; var normals = new Vector3[points]; var colours = new Color[points]; var weights = new BoneWeight[points];
            var mesh = new Mesh { name = gameObject.name, subMeshCount = fig.Skins.Length }; var mats = new Material[fig.Skins.Length]; var triangles = new int[fig.Skins.Length][];
            var at = 0;
            for (var k = 0; k < fig.Skins.Length; k++)
            {
                var s = fig.Skins[k]; var count = s.Places.Length / 3; var mean = Color.black;
                for (var v = 0; v < count; v++) mean += new Color32(s.Colours[v * 4], s.Colours[v * 4 + 1], s.Colours[v * 4 + 2], 255);
                mean /= count; var tone = Tint(s.Material, mean);
                for (var v = 0; v < count; v++)
                {
                    places[at + v] = new Vector3(s.Places[v * 3], s.Places[v * 3 + 1], s.Places[v * 3 + 2]); normals[at + v] = new Vector3(s.Normals[v * 3], s.Normals[v * 3 + 1], s.Normals[v * 3 + 2]);
                    // the shader reads the colour of a point as sway, shade, worn edge and moss: the paint comes from the material
                    var shade = Mathf.Clamp01(.85f * ((s.Colours[v * 4] + s.Colours[v * 4 + 1] + s.Colours[v * 4 + 2]) / 765f) / Mathf.Max(.01f, mean.grayscale));
                    colours[at + v] = new Color(0f, shade, .5f, 0f);
                    weights[at + v] = new BoneWeight
                    {
                        boneIndex0 = s.Bones[v * 4], boneIndex1 = s.Bones[v * 4 + 1], boneIndex2 = s.Bones[v * 4 + 2], boneIndex3 = s.Bones[v * 4 + 3],
                        weight0 = s.Weights[v * 4], weight1 = s.Weights[v * 4 + 1], weight2 = s.Weights[v * 4 + 2], weight3 = s.Weights[v * 4 + 3]
                    };
                }
                triangles[k] = new int[s.Triangles.Length]; for (var i = 0; i < s.Triangles.Length; i++) triangles[k][i] = at + s.Triangles[i];
                var m = mats[k] = new Material(like) { name = s.Material };
                m.SetColor("_Light", tone); m.SetColor("_Dark", tone * .35f); m.SetColor("_Edge", tone * 1.25f); m.SetFloat("_MossOn", 0f); m.SetFloat("_Sway", 0f);
                // whatever it was borrowed from, cloth and skin are dull: only metal shines
                var metal = s.Material == "brass" || s.Material == "iron"; m.SetFloat("_Spec", metal ? .5f : .04f); m.SetFloat("_Gloss", metal ? 36f : 20f); m.SetFloat("_Wrap", .2f);
                // no painted texture: it is laid by place in the mesh, and would swim over a body that bends
                m.DisableKeyword("_UVMAP"); m.SetTexture("_Map", Texture2D.grayTexture); m.SetTexture("_Relief", Texture2D.normalTexture); m.SetColor("_Mean", Color.gray); m.SetFloat("_Paint", 0f); m.SetFloat("_Direct", 0f); m.SetFloat("_Twist", 0f); m.SetFloat("_Depth", 0f);
                if (s.Material == "heart") { m.SetColor("_Dark", tone); m.SetFloat("_Line", 0f); }
                var lit = s.Material == "glow" ? Shader.Find("Rim/Glow") : null;
                if (lit != null) { DestroyImmediate(m); m = mats[k] = new Material(lit) { name = s.Material }; m.SetColor("_Core", new Color(3f, 1.9f, .7f)); m.SetColor("_Rim", new Color(1f, .45f, .08f)); }
                at += count;
            }
            mesh.vertices = places; mesh.normals = normals; mesh.colors = colours; mesh.boneWeights = weights; mesh.bindposes = binds;
            for (var k = 0; k < triangles.Length; k++) mesh.SetTriangles(triangles[k], k);
            var skin = gameObject.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = mesh; skin.sharedMaterials = mats; skin.bones = _bones; skin.rootBone = _bones[0];
            skin.localBounds = new Bounds(Vector3.zero, new Vector3(4f, 5f, 4f)); _was = transform.position;
        }

        // The same colours Art/Cast/look.py paints with.
        private static Color Tint(string material, Color painted) => material switch
        {
            "glow" => new Color(1f, .85f, .35f), "heart" => new Color(.85f, .16f, .10f), "brass" => new Color(.62f, .47f, .18f), "leather" => new Color(.33f, .19f, .11f),
            "rope" => new Color(.55f, .45f, .28f), "iron" => new Color(.22f, .23f, .25f), _ => painted
        };

        /// <summary>Call once a frame, after the figure has been moved. beat: 0 to 1 within the pulse of the fight.</summary>
        public void Show(FoeState f, float beat, float step)
        {
            if (step <= 0f) return; var act = f.act;
            var moved = transform.position - _was; _was = transform.position; moved.y = 0f; var far = moved.magnitude;
            if (far > 3f) far = 0f; // it was put somewhere else, it did not run there
            _speed = Mathf.Lerp(_speed, far / step, 1f - Mathf.Exp(-10f * step)); _walked += far; _clock += step; _since += step;
            if (act != _act) { _from = _act == null ? CastGatherer.Of(act, 0f, false) : _now; _act = act; _since = 0f; }
            _now = GathererStance.Mix(_from, CastGatherer.Of(act, _since, _speed > .12f), Mathf.SmoothStep(0f, 1f, _since / .16f));
            CastGatherer.Pose(_pose, _now, _walked, _speed, beat, _clock);
            Apply();
        }

        private float _close, _grip;

        /// <summary>One of the people of CastPerson. player: where the player stands, in the world. ten: whether it is the hour of the rope.</summary>
        public void ShowPerson(string who, Vector3 player, bool ten, float step)
        {
            if (step <= 0f) return; _clock += step;
            var from = transform.InverseTransformPoint(player); var flat = new Vector2(from.x, from.z).magnitude;
            _close = flat < CastPerson.TouchFrom && Mathf.Abs(from.y) < 1.5f ? _close + step : 0f;
            _grip = Mathf.MoveTowards(_grip, ten ? 1f : 0f, step * 2f);
            if (Mathf.Abs(from.y) >= 2.5f) from = new Vector3(0f, 0f, 100f); // somebody on another floor is nobody
            CastPerson.Pose(_pose, who, _clock, new N.Vector3(from.x, from.y, from.z), _close, _grip);
            Apply();
        }

        private void Apply()
        {
            for (var i = 0; i < _rig.Count; i++) { var q = _pose.Local[i]; _bones[i].localRotation = new Quaternion(q.X, q.Y, q.Z, q.W); _bones[i].localScale = Vector3.one * _pose.Size[i]; }
            _bones[0].localPosition = V(_pose.At[0]);
        }

        private void OnDestroy()
        {
            var skin = GetComponent<SkinnedMeshRenderer>(); if (skin == null) return; Destroy(skin.sharedMesh); foreach (var m in skin.sharedMaterials) Destroy(m);
        }
    }
}
