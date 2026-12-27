using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace NightHaul.Tests
{
    /// <summary>
    /// Looks round every room with occlusion culling off and on; both pictures must be the same.
    /// Needs graphics (no -nographics), so it is not part of the normal run.
    /// </summary>
    [Explicit, Category("Screenshots")]
    public class OcclusionTests : GameTestBase
    {
        const int Width = 320;
        const int Height = 144;
        const int Directions = 8;

        protected override bool WithTeammate => false;

        [UnityTest, Timeout(600000)]
        public IEnumerator CullingNeverHidesWhatYouCanSee()
        {
            Session.Hud.Canvas.gameObject.SetActive(false);
            var view = Player.View;
            Player.enabled = false;
            view.transform.SetParent(null);
            view.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            view.cullingMask &= ~(1 << GameLayers.FirstPerson);
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            view.targetTexture = target;
            yield return null;

            Color32[] Photograph(bool culling)
            {
                view.useOcclusionCulling = culling;
                ScreenshotTour.Render(view, target);
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                RenderTexture.active = null;
                return picture.GetPixels32();
            }

            int pictures = 0;
            var faults = new List<string>();
            foreach (var room in HousePlan.Rooms)
            {
                foreach (var foot in PlacesToStand(room))
                {
                    foreach (float eyes in new[] { 1.55f, 0.85f })
                    {
                        for (int i = 0; i < Directions; i++)
                        {
                            view.transform.SetPositionAndRotation(foot + Vector3.up * eyes, Quaternion.Euler(i % 2 * 14f, i * 360f / Directions, 0f));
                            var whole = Photograph(false);
                            var culled = Photograph(true);
                            int different = whole.Where((c, p) => Mathf.Abs(c.r - culled[p].r) + Mathf.Abs(c.g - culled[p].g) + Mathf.Abs(c.b - culled[p].b) > 12).Count();
                            pictures++;
                            if (different > 25)
                            {
                                faults.Add($"{room.Name} at {view.transform.position} facing {i * 360 / Directions}: {different} pixels");
                            }
                        }
                    }
                    yield return null;
                }
            }
            Debug.Log($"Compared {pictures} views, {faults.Count} differ");
            Assert.That(faults, Is.Empty, string.Join("\n", faults.Take(40)));
        }

        static IEnumerable<Vector3> PlacesToStand(HousePlan.Room room)
        {
            for (float x = room.Floor.xMin + 0.6f; x < room.Floor.xMax - 0.3f; x += 1.7f)
            {
                for (float z = room.Floor.yMin + 0.6f; z < room.Floor.yMax - 0.3f; z += 1.7f)
                {
                    if (NavMesh.SamplePosition(new Vector3(x, room.Y, z), out var hit, 0.4f, NavMesh.AllAreas))
                    {
                        yield return hit.position;
                    }
                }
            }
        }
    }
}
