using UnityEngine;

namespace StorybookFarm.Client.Sample
{
    public enum CameraMode { First, Close, Far }

    // Where one camera stands. The numbers are those of Docs/Design/03-LOOK-AND-CAMERA.md.
    public readonly struct CameraPlace
    {
        public readonly float Back, Right, Up, Pitch, Field, FastField, FastBack, LookUp, LookDown;
        public CameraPlace(float back, float right, float up, float pitch, float field, float look,
            float fastField = 0f, float fastBack = 0f)
        {
            Back = back; Right = right; Up = up; Pitch = pitch; Field = field; LookUp = LookDown = look;
            FastField = fastField > 0f ? fastField : field;
            FastBack = fastBack > 0f ? fastBack : back;
        }
    }

    public static class CameraTuning
    {
        public const float NearPlane = .05f, FarPlane = 900f;
        // The head the camera turns around, and the ball that must fit between it and the camera.
        public const float HeadHeight = 1.62f, Ball = .3f;
        public const float ReturnSeconds = .4f, ChangeSeconds = .25f;
        public const float SeeAheadSeconds = .6f, WallHalfWidth = .6f;
        public const float BodyHiddenBelow = .8f;
        public const float SwingAfterSeconds = 1.2f, SwingRate = 2.2f;
        public const float CarBehindSeconds = .25f, CarGlanceSeconds = 1f, CarGlance = 110f;
        public const float WorkUp = 4.2f, WorkPitch = 28f;
        public const float LeastField = 45f, MostField = 80f;

        private static readonly CameraPlace[] Foot =
        {
            new CameraPlace(0f, 0f, HeadHeight, 0f, 60f, 75f),
            new CameraPlace(2.2f, .55f, 1.75f, 0f, 52f, 60f),
            new CameraPlace(5f, .7f, 2.75f, 12f, 50f, 60f)
        };

        private static readonly CameraPlace[] Car =
        {
            new CameraPlace(-.1f, -.38f, 1.42f, 0f, 58f, 45f, 62f),
            new CameraPlace(4.8f, 0f, 2f, 6f, 58f, 45f, 64f),
            new CameraPlace(7.4f, 0f, 3.1f, 10f, 58f, 45f, 64f, 9f)
        };

        public static CameraPlace Of(CameraMode mode, bool driving) => (driving ? Car : Foot)[(int)mode];
    }

    // What the player chose. On foot and in the car are remembered separately.
    public static class CameraChoice
    {
        private const string Key = "sample.camera.";

        // -cameraMode first, close or far: a review run that leaves the player's own choice alone.
        private static readonly CameraMode? asked = Asked();

        private static CameraMode? Asked()
        {
            var args = System.Environment.GetCommandLineArgs();
            var at = System.Array.IndexOf(args, "-cameraMode");
            return at >= 0 && at + 1 < args.Length && System.Enum.TryParse<CameraMode>(args[at + 1], true, out var mode)
                ? mode : (CameraMode?)null;
        }

        public static CameraMode Mode(bool driving) => asked ??
            (CameraMode)Mathf.Clamp(PlayerPrefs.GetInt(Key + (driving ? "car" : "foot"), (int)CameraMode.First), 0, 2);

        public static void Keep(bool driving, CameraMode mode)
        {
            PlayerPrefs.SetInt(Key + (driving ? "car" : "foot"), (int)mode);
            PlayerPrefs.Save();
        }

        // Added to every camera's own field of view, so the three keep their character.
        public static float WiderBy
        {
            get => PlayerPrefs.GetFloat(Key + "wider", 0f);
            set => PlayerPrefs.SetFloat(Key + "wider", Mathf.Clamp(value, -20f, 30f));
        }

        public static float Sensitivity(CameraMode mode) => PlayerPrefs.GetFloat(Key + "speed." + mode, 1f);
        public static void SetSensitivity(CameraMode mode, float value) =>
            PlayerPrefs.SetFloat(Key + "speed." + mode, Mathf.Clamp(value, .2f, 3f));

        public static bool Inverted
        {
            get => PlayerPrefs.GetInt(Key + "inverted", 0) == 1;
            set => PlayerPrefs.SetInt(Key + "inverted", value ? 1 : 0);
        }
    }
}
