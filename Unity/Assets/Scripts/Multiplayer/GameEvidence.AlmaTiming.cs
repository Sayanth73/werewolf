using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    public sealed partial class GameEvidence
    {
        [Serializable]
        sealed class AlmaFrameReport
        {
            public float[] frameMs;
            public float[] mainThreadMs;
            public float[] gpuMs;
            public int[] drawCalls;
        }

        static bool PositiveFinite(double value) => value > 0 && value <= float.MaxValue &&
            !double.IsNaN(value) && !double.IsInfinity(value);

        // Task.Yield resumes on Unity's main-thread context. Check frameCount so every
        // sample belongs to a new rendered frame, even if a continuation runs early.
        static async Task WaitForAlmaFrame()
        {
            int previous = Time.frameCount;
            do { await Task.Yield(); } while (Time.frameCount == previous);
        }

        async Task MeasureAlmaFrames(bool night)
        {
            var frame = new List<float>(30);
            var main = new List<float>(30);
            var gpu = new List<float>(30);
            var calls = new List<int>(30);
            ProfilerRecorder mainRecorder = default;
            ProfilerRecorder drawRecorder = default;
            bool mainStarted = false, drawStarted = false;
            var watch = Stopwatch.StartNew();
            bool gpuAvailable = true;
            int sampledFrames = 0;
            try
            {
                try
                {
                    mainRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
                    mainStarted = true;
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("Alma QA main-thread counter unavailable: " + e.Message); }
                try
                {
                    drawRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 15);
                    drawStarted = true;
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("Alma QA draw-call counter unavailable: " + e.Message); }

                await WaitForAlmaFrame();
                await WaitForAlmaFrame();
                for (int i = 0; i < 30 && (i == 0 || watch.Elapsed.TotalSeconds < 3); i++)
                {
                    if (gpuAvailable)
                    {
                        try { FrameTimingManager.CaptureFrameTimings(); }
                        catch (Exception) { gpuAvailable = false; }
                    }
                    await WaitForAlmaFrame();
                    sampledFrames++;
                    double elapsedMs = Time.unscaledDeltaTime * 1000.0;
                    if (PositiveFinite(elapsedMs)) frame.Add((float)elapsedMs);

                    if (mainStarted && mainRecorder.Valid && mainRecorder.Count > 0)
                    {
                        double value = mainRecorder.LastValue / 1000000.0;
                        if (PositiveFinite(value)) main.Add((float)value);
                    }
                    if (drawStarted && drawRecorder.Valid && drawRecorder.Count > 0)
                    {
                        long value = drawRecorder.LastValue;
                        if (value > 0 && value <= int.MaxValue) calls.Add((int)value);
                    }
                }
                if (gpuAvailable && sampledFrames > 0)
                {
                    // Fetch once: each returned entry is a distinct captured frame timing.
                    // Repeated polling could return the same delayed GPU result.
                    var timings = new FrameTiming[sampledFrames];
                    try
                    {
                        uint count = FrameTimingManager.GetLatestTimings((uint)sampledFrames, timings);
                        for (int i = 0; i < count; i++)
                            if (PositiveFinite(timings[i].gpuFrameTime)) gpu.Add((float)timings[i].gpuFrameTime);
                    }
                    catch (Exception) { gpu.Clear(); }
                }
            }
            finally
            {
                try { if (drawStarted) drawRecorder.Dispose(); }
                finally { if (mainStarted) mainRecorder.Dispose(); }
            }
            var report = new AlmaFrameReport { frameMs = frame.ToArray(), mainThreadMs = main.ToArray(),
                gpuMs = gpu.ToArray(), drawCalls = calls.ToArray() };
            Directory.CreateDirectory(captureDirectory);
            File.WriteAllText(Path.Combine(captureDirectory, night ? "alma-night.json" : "alma-day.json"),
                JsonUtility.ToJson(report));
        }
    }
}
