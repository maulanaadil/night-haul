using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Jumps to another patch of snow many times a second. Costs one material property, and no light.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class TvStatic : MonoBehaviour
    {
        const float JumpsPerSecond = 18f;

        static readonly int Snow = Shader.PropertyToID("_BaseMap_ST");

        Material screen;
        float nextJump;

        void Awake() => screen = GetComponent<Renderer>().material;

        void OnDestroy() => Destroy(screen);

        void Update()
        {
            if (Time.time < nextJump)
            {
                return;
            }
            nextJump = Time.time + 1f / JumpsPerSecond;
            screen.SetVector(Snow, new Vector4(1f, 1f, Random.value, Random.value));
        }
    }
}
