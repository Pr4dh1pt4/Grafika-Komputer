using Unity.Profiling;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Membaca counter rendering Unity (sama dengan jendela Stats / modul Rendering pada Profiler)
    /// lewat ProfilerRecorder. Di Editor dan Development Build nilainya tersedia; pada build biasa
    /// sebagian counter bisa tidak tersedia (ditampilkan "n/a").
    /// </summary>
    public sealed class RenderStats : System.IDisposable
    {
        public static readonly string[] CounterNames =
        {
            "Batches Count", "SetPass Calls Count", "Draw Calls Count",
            "Triangles Count", "Vertices Count", "Shadow Casters Count",
        };
        public static readonly string[] ShortNames = { "batches", "setpass", "drawcalls", "triangles", "vertices", "shadow_casters" };

        readonly ProfilerRecorder[] recorders = new ProfilerRecorder[CounterNames.Length];
        ProfilerRecorder textureMemory;

        public RenderStats()
        {
            for (int i = 0; i < CounterNames.Length; i++)
                recorders[i] = ProfilerRecorder.StartNew(ProfilerCategory.Render, CounterNames[i]);
            textureMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory");
        }

        public bool IsValid(int i) => recorders[i].Valid;
        public long Value(int i) => recorders[i].Valid ? recorders[i].LastValue : -1;

        public float TextureMemoryMB =>
            textureMemory.Valid ? textureMemory.LastValue / (1024f * 1024f) : Texture.currentTextureMemory / (1024f * 1024f);

        public static string Format(long v)
        {
            if (v < 0) return "n/a";
            if (v >= 1000000) return (v / 1000000f).ToString("0.00") + " M";
            if (v >= 10000) return (v / 1000f).ToString("0.0") + " k";
            return v.ToString();
        }

        public void Dispose()
        {
            for (int i = 0; i < recorders.Length; i++) recorders[i].Dispose();
            textureMemory.Dispose();
        }
    }
}
