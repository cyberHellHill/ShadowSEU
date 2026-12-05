using UnityEngine;

namespace ShadowSEU
{
    // London plane bark alternates between older grey-green plates and smooth, pale exposed patches.
    internal sealed class PlaneBarkFinish : MonoBehaviour
    {
        private Texture2D albedo, normals;

        internal Material Create(Material standard)
        {
            const int size = 256;
            Color32[] pixels = new Color32[size * size];
            Color32[] relief = new Color32[pixels.Length];
            float[] height = new float[pixels.Length];
            Color charcoal = new Color(.36f, .36f, .28f), olive = new Color(.47f, .47f, .35f);
            Color warmAsh = new Color(.60f, .58f, .47f), exposed = new Color(.72f, .71f, .62f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float bend = (TileNoise(u, v, 4f, 6f, 11.7f) - .5f) * .135f;
                    float chips = TileNoise(Mathf.Repeat(u + bend, 1f), v, 8f, 5f, 29.1f);
                    float minor = TileNoise(u, v, 17f, 13f, 7.7f);
                    float grain = TileNoise(u, v, 57f, 43f, 43.4f);
                    float shape = chips * .80f + minor * .20f;
                    float middle = Transition(.405f, shape), light = Transition(.50f, shape), pale = Transition(.585f, shape);
                    Color tone = Color.Lerp(charcoal, olive, middle);
                    tone = Color.Lerp(tone, warmAsh, light);
                    tone = Color.Lerp(tone, exposed, pale);
                    tone *= .94f + .12f * grain;
                    tone.a = 1f;
                    pixels[y * size + x] = tone;
                    height[y * size + x] = (1f - .25f * middle - .35f * light - .25f * pale) + grain * .13f;
                }

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = height[y * size + (x + 1) % size] - height[y * size + (x + size - 1) % size];
                    float dy = height[((y + 1) % size) * size + x] - height[((y + size - 1) % size) * size + x];
                    Vector3 normal = new Vector3(-dx * 1.3f, -dy * 1.3f, 1f).normalized;
                    relief[y * size + x] = new Color32(255, Pack(normal.y), 255, Pack(normal.x));
                }

            albedo = CreateTexture("London plane peeling bark albedo", size, pixels, false);
            normals = CreateTexture("London plane peeling bark normal", size, relief, true);
            var material = new Material(standard) { color = Color.white, mainTexture = albedo };
            material.SetFloat("_Glossiness", .12f);
            material.SetTexture("_BumpMap", normals);
            material.SetFloat("_BumpScale", .68f);
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        private static float Transition(float edge, float value) => Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(edge - .014f, edge + .014f, value));

        private static byte Pack(float value) => (byte)Mathf.RoundToInt((value * .5f + .5f) * 255f);

        private static float TileNoise(float u, float v, float repeatX, float repeatY, float seed)
        {
            float x = seed + u * repeatX, y = seed * .67f + v * repeatY;
            float first = Mathf.Lerp(Mathf.PerlinNoise(x, y), Mathf.PerlinNoise(x - repeatX, y), u);
            float last = Mathf.Lerp(Mathf.PerlinNoise(x, y - repeatY), Mathf.PerlinNoise(x - repeatX, y - repeatY), u);
            return Mathf.Lerp(first, last, v);
        }

        private static Texture2D CreateTexture(string name, int size, Color32[] pixels, bool linear)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, linear) {
                name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (albedo != null) Destroy(albedo);
            if (normals != null) Destroy(normals);
        }
    }
}
