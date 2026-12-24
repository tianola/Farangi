using System.Collections.Generic;
using StorybookFarm.Protocol;
using UnityEngine;

namespace StorybookFarm.Client
{
    // The -cameraProbe review tool: it drives the real follow camera through a script and logs how
    // smoothly it moved. Inert without the flag.
    public sealed partial class FarmGame
    {
        // ---- scripted camera probe ----
        // -cameraProbe drives the real follow camera through a fixed movement script with no
        // server, and logs per-frame camera rotation so the smoothness claim is measured rather
        // than asserted. It feeds the same input path the keyboard would, so the probe exercises
        // the shipping controller (damping, dead zone, look-ahead) and not a review camera.
        // -cameraProbe runs the offline pass; -cameraProbeNet joins a local server first and
        // measures the same script with server reconciliation live, which is the only way to
        // see correction jitter that the offline run cannot produce.
        private static bool HasFlag(string flag) =>
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), flag) >= 0;
        private readonly bool cameraProbeNet = HasFlag("-cameraProbeNet");
        private readonly bool cameraProbe = HasFlag("-cameraProbe") || HasFlag("-cameraProbeNet");
        private readonly List<float> probeSteps = new List<float>();
        private readonly List<float> probePhaseSteps = new List<float>();
        private readonly List<string> probeReport = new List<string>();
        private float probeTime;
        private int probePhase = -1;
        private bool probeShot;
        private bool probeDone;
        private Quaternion probeLastRotation = Quaternion.identity;
        private Vector3 probeLastPosition = Vector3.zero;
        private float probePrevRate;
        private float probePhaseSumRate;
        private float probePhaseMaxJerk;
        private float probePhaseMaxPosStep;
        private float probePhaseSeconds;
        private float probeGlobalSumRate;
        private int probePhaseSpikes;
        private float probeGroundSpeed;
        private float probePhaseDistance;

        private Vector2 probeLastWalkPoint;
        // Sticky per run (true if the server had this session mounted for any measured frame) and
        // the state each phase ended in, which is what makes a sprint sample comparable to the
        // offline pass.
        private bool probeMounted;
        private bool probePhaseMounted;
        private string probePhaseVehicle = string.Empty;
        private float probeMountDeadline;
        private float probeMountNextTry;
        private int probeMountPhase = -1;
        private int probePhaseFrames;
        private float probeGlobalMaxStep;
        private float probeGlobalMaxJerk;
        private float probeGlobalMaxPosStep;
        private string probeMaxPosPhase = string.Empty;
        private float probeMaxPosDt;
        private string probeBlocker = "nothing";
        private float probeMaxCorrection;
        private int probeGlobalSpikes;
        private int probeHitches;

        // The bounds and the teleport/hitch rules live in CameraProbeMetric so the EditMode tests
        // can prove the detector still catches a real jump (and still ignores a clean sprint).

        // vehicle is null for on-foot phases; speed is the offline scripted multiplier (the
        // vehicle's own speed factor), so the offline pass runs the same paces a server would.
        private static readonly (string name, float seconds, Vector2 axes, string vehicle, float speed)[] ProbeScript =
        {
            ("idle", 2.5f, Vector2.zero, null, 1f),
            ("walk", 3f, new Vector2(0, 1), null, 1f),
            ("turn", 3.5f, new Vector2(0, 1), null, 1f),
            ("sprint", 3f, new Vector2(0, 1), "bicycle", 1.9f),
            ("reverse", 1.5f, new Vector2(0, -1), null, 1f),
            // The car is the fastest vehicle (4.2x walk, 14.7 m/s): the phase that shows whether
            // reconciliation and the spike bound still hold well above bicycle speed.
            ("drive", 3f, new Vector2(0, 1), "car", 4.2f),
            ("stop", 2.5f, Vector2.zero, null, 1f),
        };


        private Vector2 ProbeAxes()
        {
            // The scripted clock starts at the first authoritative move, so the join round trip
            // never eats an idle phase or skews a phase boundary.
            if (cameraProbeNet && !session.Connected) return Vector2.zero;
            probeTime += Time.deltaTime;
            float start = 0f;
            int index = ProbeScript.Length - 1;
            for (int i = 0; i < ProbeScript.Length; i++)
            {
                if (probeTime < start + ProbeScript[i].seconds) { index = i; break; }
                start += ProbeScript[i].seconds;
            }
            if (index != probePhase)
            {
                if (probePhase >= 0) FinishProbePhase(probePhase);
                probePhase = index;
                probeShot = false;
            }
            var phase = ProbeScript[index];
            var axes = phase.axes;
            // Fast movement is a vehicle in this game, so the networked pass asks the server to
            // mount the vehicle the phase names and to dismount after it (the grant itself is the
            // dev-only Farm:ProbeVehicle flag). Waiting for the authoritative vehicle and flag
            // keeps walk/turn/reverse at their offline speeds and proves the phase really rode the
            // vehicle it reports, instead of trusting the client's own guess.
            if (cameraProbeNet && probeMountPhase != index)
            {
                var local = session.Store.LocalPlayer;
                bool mounted = local?.mounted ?? false;
                bool wantMount = phase.vehicle != null;
                bool settled = wantMount
                    ? mounted && string.Equals(local?.vehicle ?? string.Empty, phase.vehicle,
                        System.StringComparison.Ordinal)
                    : !mounted;
                if (!settled)
                {
                    if (probeMountDeadline == 0f) probeMountDeadline = Time.time + 6f;
                    if (Time.time < probeMountDeadline)
                    {
                        if (Time.time >= probeMountNextTry)
                        {
                            session.QueueCommand(new FarmAction
                            {
                                commandId = System.Guid.NewGuid().ToString(),
                                action = wantMount ? "mount" : "dismount",
                                vehicle = phase.vehicle
                            });
                            probeMountNextTry = Time.time + .5f;
                        }
                        return Vector2.zero;
                    }
                    Debug.LogWarning("[StorybookFarm.CameraProbe] server did not " +
                        (wantMount ? "mount a " + phase.vehicle : "dismount") +
                        "; phase speed is not comparable to offline.");
                }
                probeMountPhase = index;
                probeMountDeadline = 0f;
            }
            // The turn phase walks a slow arc so the camera has to lead a continuously changing
            // heading, which is where a bad follow loop shows up as wobble.
            if (phase.name == "turn")
            {
                float t = probeTime - start;
                float angle = t * 1.15f;
                axes = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            // One gameplay screenshot per phase, taken once the camera has had a moment to settle.
            if (!probeShot && probeTime - start > phase.seconds * .45f)
            {
                probeShot = true;
                CaptureProbe(phase.name);
            }
            return axes;
        }

        private void CaptureProbe(string phase)
        {
            if (PerformanceProfile.ProbeSeconds > 0f) return;
            var args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-cameraProbeDir");
            string dir = at >= 0 && at + 1 < args.Length ? args[at + 1] : "camera-probe";
            System.IO.Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "probe-" + phase + ".png"));
        }

        private void ProbeMeasure(float dt)
        {
            if (dt <= 0f || probeDone) return;
            // A phase is only comparable to the offline pass when the server had the player mounted
            // for it, so the ride state is recorded with the samples. Reading it once at the end
            // would always say false: the run dismounts as soon as the sprint phase is over.
            // probeMounted is sticky for the run ("this run rode at all"); the phase flag keeps the
            // state the phase settled in, so a phase that ends on foot cannot claim a bike sprint.
            var local = session.Store.LocalPlayer;
            var mountedNow = cameraProbeNet && (local?.mounted ?? false);
            probeMounted |= mountedNow;
            probePhaseMounted = mountedNow;
            probePhaseVehicle = mountedNow ? local.vehicle ?? string.Empty : string.Empty;
            // The first sample defines the reference frame: the camera starts at an authored
            // rotation, so measuring against identity would report one fake monster step.
            if (probeSteps.Count == 0)
            {
                probeLastRotation = cameraTransform.rotation;
                probeLastPosition = cameraTransform.position;
            }
            // Real ground speed of the scripted phase, measured from the client's own position:
            // it is what proves a networked sprint phase actually ran at sprint speed.
            if (probePhaseFrames == 0) probeLastWalkPoint = predicted;
            else probePhaseDistance += Vector2.Distance(probeLastWalkPoint, predicted);
            probeLastWalkPoint = predicted;
            probePhaseSeconds += dt;
            float step = Quaternion.Angle(probeLastRotation, cameraTransform.rotation);
            float rate = step / dt;
            float jerk = Mathf.Abs(rate - probePrevRate);
            float posStep = Vector3.Distance(probeLastPosition, cameraTransform.position);
            probePrevRate = rate;
            probeSteps.Add(step);
            probePhaseSteps.Add(step);
            probePhaseFrames++;
            probePhaseSumRate += rate;
            probeGlobalSumRate += rate;
            if (step > probeGlobalMaxStep) probeGlobalMaxStep = step;
            if (jerk > probeGlobalMaxJerk) probeGlobalMaxJerk = jerk;
            if (jerk > probePhaseMaxJerk) probePhaseMaxJerk = jerk;
            if (posStep > probeGlobalMaxPosStep)
            {
                probeGlobalMaxPosStep = posStep;
                probeMaxPosPhase = ProbeScript[Mathf.Max(0, probePhase)].name;
                probeMaxPosDt = dt;
                var blocker = (sample?.Camera as Sample.PlayerCamera)?.Blocker ?? default;
                probeBlocker = blocker.collider == null ? "nothing" : blocker.collider.name + blocker.point + " head=" + predicted;
            }
            // A frame longer than 50 ms is a hitch (the screenshot capture itself stalls a frame),
            // not camera jitter: at a fixed follow rate the camera legitimately covers more ground
            // in a long frame. Count hitches separately and keep the smoothness test on real frames.
            if (CameraProbeMetric.IsHitch(dt)) probeHitches++;
            else
            {
                // The per-phase position number is the worst step on a frame the spike rule
                // actually judged, so it can be read against the same bounds as the spikes.
                if (posStep > probePhaseMaxPosStep) probePhaseMaxPosStep = posStep;
                if (CameraProbeMetric.IsSpike(dt, step, jerk, posStep, probeGroundSpeed))
                {
                    probeGlobalSpikes++;
                    probePhaseSpikes++;
                }
            }
            probeLastRotation = cameraTransform.rotation;
            probeLastPosition = cameraTransform.position;

            if (probeTime >= TotalProbeSeconds() - .001f)
            {
                FinishProbePhase(probePhase);
                Debug.Log("[StorybookFarm.CameraProbe] mode=" + (cameraProbeNet ? "networked" : "offline") +
                    " mounted=" + probeMounted +
                    " frames=" + probeSteps.Count +
                    " p95Step=" + Percentile(probeSteps, .95f).ToString("0.000") + "deg" +
                    " maxStep=" + probeGlobalMaxStep.ToString("0.000") + "deg" +
                    " maxJerk=" + probeGlobalMaxJerk.ToString("0") + "deg/s" +
                    " maxPosStep=" + probeGlobalMaxPosStep.ToString("0.000") + "m" +
                    " blockedBy=" + probeBlocker +
                    " at=" + probeMaxPosPhase + "/" + probeMaxPosDt.ToString("0.000") + "s" +
                    " maxCorrection=" + probeMaxCorrection.ToString("0.000") + "m" +
                    " spikes=" + probeGlobalSpikes +
                    (probeGlobalSpikes == 0 ? " smooth" : " JITTER") +
                    " hitches=" + probeHitches +
                    " meanStep=" + (probeSteps.Count == 0 ? 0f : probeGlobalSumRate / probeSteps.Count).ToString("0.000") + "deg" +
                    " | " + string.Join(" | ", probeReport));
                probeDone = true;
            }
        }

        private static float TotalProbeSeconds()
        {
            float total = 0f;
            foreach (var phase in ProbeScript) total += phase.seconds;
            return total;
        }

        // Per-phase summary: the max single-frame step is the jitter number that matters, the
        // mean rate is context (a turn is supposed to move the camera).
        private void FinishProbePhase(int index)
        {
            if (index < 0 || probePhaseFrames == 0) return;
            probeReport.Add(ProbeScript[index].name +
                "(frames=" + probePhaseFrames +
                ",meanRate=" + (probePhaseSumRate / probePhaseFrames).ToString("0") + "deg/s" +
                ",speed=" + (probePhaseDistance / Mathf.Max(.001f, probePhaseSeconds)).ToString("0.0") + "m/s" +
                ",mounted=" + probePhaseMounted +
                ",vehicle=" + (probePhaseVehicle.Length == 0 ? "foot" : probePhaseVehicle) +
                ",spikes=" + probePhaseSpikes +
                ",pos=" + probePhaseMaxPosStep.ToString("0.000") + "m" +
                ",p95=" + Percentile(probePhaseSteps, .95f).ToString("0.000") +
                ",max=" + Percentile(probePhaseSteps, 1f).ToString("0.000") +
                ",jerk=" + probePhaseMaxJerk.ToString("0") + ")");
            probePhaseSteps.Clear();
            probePhaseSumRate = 0f; probePhaseMaxJerk = 0f; probePhaseFrames = 0;
            probePhaseDistance = 0f; probePhaseSeconds = 0f; probePhaseSpikes = 0;
            probePhaseMaxPosStep = 0f;
            probePhaseMounted = false;
            probePhaseVehicle = string.Empty;
        }

        private static float Percentile(List<float> values, float at)
        {
            if (values.Count == 0) return 0f;
            var sorted = new List<float>(values);
            sorted.Sort();
            return sorted[Mathf.Clamp(Mathf.RoundToInt(at * (sorted.Count - 1)), 0, sorted.Count - 1)];
        }
    }
}
