using System.Collections;
using System.IO;
using UnityEngine;

namespace EnglishStrike
{
    // Local player diagnostics invoked only by the explicit visual capture argument.
    internal static class WuhanStreetCapture
    {
        public static IEnumerator Take(GameSession game, string folder)
        {
            var motor = game.player;
            var camera = motor.viewCamera;
            var playerPosition = motor.transform.position;
            float playerYaw = motor.transform.eulerAngles.y;
            var eye = camera.transform;
            var position = eye.localPosition;
            var rotation = eye.localRotation;
            float fov = camera.fieldOfView;
            motor.enabled = false;
            camera.fieldOfView = 63;
            try
            {
                yield return Shot(new Vector3(-5.2f, 1.68f, -21f), new Vector3(.6f, 4.95f, 48f), "01-street");
                yield return Shot(new Vector3(-10.2f, 1.68f, -6.65f), new Vector3(-16.4f, 3.0f, .0f), "02-shopfront");
                yield return Shot(new Vector3(5.6f, 1.68f, 23f), new Vector3(-4.4f, 7.1f, 77f), "03-upper-street");
                foreach (var enemy in Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                {
                    if (!enemy.routeCombatant || !enemy.stableId.StartsWith("wuhan-patrol-1-")) continue;
                    Vector3 location = enemy.transform.position;
                    var toward = enemy.transform.forward;
                    yield return Shot(location + toward * 3.45f + Vector3.up * 1.61f + enemy.transform.right * 1.05f,
                        enemy.visual.position + Vector3.up * (enemy.kind == EnemyBrain.Kind.Drone ? 1.88f : 1.23f),
                        "04-" + enemy.kind.ToString().ToLowerInvariant());
                }
            }
            finally
            {
                eye.localPosition = position;
                eye.localRotation = rotation;
                camera.fieldOfView = fov;
                motor.enabled = true;
                motor.Teleport(playerPosition, playerYaw);
            }

            IEnumerator Shot(Vector3 where, Vector3 look, string name)
            {
                float timescale = Time.timeScale;
                Time.timeScale = 0;
                eye.SetPositionAndRotation(where, Quaternion.LookRotation(look - where));
                try
                {
                    yield return new WaitForSecondsRealtime(.40f);
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
                    yield return new WaitForSecondsRealtime(.15f);
                }
                finally { Time.timeScale = timescale; }
            }
        }
    }
}
